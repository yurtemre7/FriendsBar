using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>
/// Points to friends' pings that appear out of view. Only reads the pings the game itself shows, so ones
/// it hides because the friend is too far away stay hidden.
/// </summary>
internal sealed class PingHintsController : MonoBehaviour
{
    private static readonly Color PretendColor = new(1f, 0.6f, 0.2f);

    /// <summary>A friend's latest ping. The game destroys its marker after two seconds.</summary>
    private sealed class Ping(string name, Color color, Vector3 point, float since)
    {
        internal readonly string Name = name;
        internal readonly Color Color = color;
        internal readonly Vector3 Point = point;
        internal readonly float Since = since;
        internal GameObject? Marker;
        internal bool? Missed;
        internal PingHintView? View;
    }

    private readonly Dictionary<Character, Ping> pings = [];
    private readonly List<(float X, float Y)> taken = [];
    private readonly FailureLimit failures = new();

    private Ping? pretend;
    private int pretendNumber = -1;
    private FriendBarsConfig config = null!;

    internal static void Launch(FriendBarsConfig config)
    {
        var host = new GameObject("FriendsBar ping hints") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(host);
        host.AddComponent<PingHintsController>().config = config;
    }

    // After the game has moved the camera, so hints don't lag behind.
    private void LateUpdate()
    {
        if (failures.Blocks(Time.unscaledTime))
        {
            return;
        }

        try
        {
            UpdateHints();
        }
        catch (Exception e)
        {
            failures.Add(Time.unscaledTime);
            RemoveAll();
            Plugin.Log.LogError(
                failures.GaveUp
                    ? $"Ping hints are off until the game restarts: {e}"
                    : $"Couldn't update ping hints, trying again soon: {e}");
        }
    }

    private void UpdateHints()
    {
        GUIManager gui = GUIManager.instance;
        Camera? camera = MainCamera.instance != null ? MainCamera.instance.cam : null;
        if (!config.PingHints.Value || gui == null || gui.hudCanvas == null || camera == null
            || Character.localCharacter == null)
        {
            RemoveAll();
            return;
        }

        FindPings();
        FindPretendPing(camera);

        taken.Clear();
        foreach (Ping ping in pings.Values)
        {
            Show(ping, gui.hudCanvas, camera);
        }
        if (pretend != null)
        {
            Show(pretend, gui.hudCanvas, camera);
        }
    }

    private void FindPings()
    {
        foreach (Character gone in pings.Keys.Where(character => character == null).ToList())
        {
            Remove(pings[gone]);
            pings.Remove(gone);
        }

        foreach (Character character in PlayerHandler.GetAllPlayerCharacters())
        {
            if (character == null || character.IsLocal || !character.TryGetComponent(out PointPinger pinger))
            {
                continue;
            }

            GameObject marker = pinger.pingInstance;
            bool known = pings.TryGetValue(character, out Ping ping);
            if (marker == null || (known && ping.Marker == marker))
            {
                continue;
            }

            if (known)
            {
                Remove(ping);
            }
            pings[character] = new Ping(
                character.characterName ?? "", character.refs.customization.PlayerColor,
                marker.transform.position, Time.time) { Marker = marker };
        }
    }

    private void FindPretendPing(Camera camera)
    {
        if (!config.Preview.Value)
        {
            Remove(pretend);
            pretend = null;
            return;
        }

        PretendPing made = PretendPing.At(Time.time);
        if (made.Number == pretendNumber)
        {
            return;
        }

        pretendNumber = made.Number;
        Remove(pretend);
        (Vector3 right, Vector3 forward) = LevelAxes(camera);
        Vector3 point = camera.transform.position
            + right * made.Right + Vector3.up * made.Up + forward * made.Forward;
        pretend = new Ping("Pretend climber", PretendColor, point, Time.time);
    }

    private void Show(Ping ping, Canvas canvas, Camera camera)
    {
        Vector3 screen = camera.WorldToScreenPoint(ping.Point);
        bool inView = PingRules.IsInView(
            new ScreenSpot(screen.x, screen.y, screen.z), camera.pixelWidth, camera.pixelHeight);
        ping.Missed ??= !inView;

        float age = Time.time - ping.Since;
        if (!PingRules.ShowsHint(ping.Missed.Value, age, ping.Marker != null, inView))
        {
            Remove(ping);
            return;
        }

        float scale = config.Scale.Value * PingRules.Pop(age);
        (float X, float Y) spot = (screen.x, screen.y);
        float? angle = null;
        if (!inView)
        {
            (Vector3 right, Vector3 forward) = LevelAxes(camera);
            Vector3 way = ping.Point - camera.transform.position;
            float pitch = Mathf.Asin(Mathf.Clamp(camera.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            (float X, float Y) turn = PingRules.Turn(
                Vector3.Dot(way, right), way.y, Vector3.Dot(way, forward), pitch);
            angle = PingRules.Angle(turn);

            float pixels = config.Scale.Value * canvas.scaleFactor;
            spot = PingRules.Free(
                PingRules.EdgeSpot(turn, camera.pixelWidth, camera.pixelHeight), taken,
                PingHintView.Width * pixels, PingHintView.Height * pixels);
            taken.Add(spot);
        }

        var canvasRect = (RectTransform)canvas.transform;
        Camera? uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, new Vector2(spot.X, spot.Y), uiCamera, out Vector2 point);

        // Measured from whoever is being watched, like the distances in the corner list.
        float distance = Vector3.Distance(Character.observedCharacter.VirtualCenter, ping.Point)
            * CharacterStats.unitsToMeters;
        // A scene change destroys the canvas and the hint with it.
        ping.View = ping.View != null ? ping.View : PingHintView.Create(canvas.transform);
        ping.View.Show(
            canvasRect.pivot, point, angle, $"{ping.Name}  {Mathf.RoundToInt(distance)} m", ping.Color,
            scale, PingRules.Alpha(age));
    }

    /// <summary>The camera's right side stays level even when it looks straight up or down.</summary>
    private static (Vector3 Right, Vector3 Forward) LevelAxes(Camera camera)
    {
        Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
        return (right, Vector3.Cross(right, Vector3.up));
    }

    private void RemoveAll()
    {
        foreach (Ping ping in pings.Values)
        {
            Remove(ping);
        }
        pings.Clear();
        Remove(pretend);
        pretend = null;
    }

    private static void Remove(Ping? ping)
    {
        if (ping != null && ping.View != null)
        {
            Destroy(ping.View.gameObject);
            ping.View = null;
        }
    }
}
