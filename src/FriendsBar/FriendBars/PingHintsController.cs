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
    // In the engine's units. Pretend pings look for a surface this far.
    private const float PretendReach = 200f;

    // Keeps the arrow above the hand, as a share of the screen's height.
    private const float HandHeight = 0.07f;

    /// <summary>A friend's latest ping. The game destroys its marker after two seconds.</summary>
    private sealed class Ping(
        Character character, string name, Vector3 point, Vector3 normal, Vector3 pointing, Color? color = null)
    {
        internal readonly Character Character = character;
        internal readonly string Name = name;
        internal readonly Color Color = color ?? character.refs.customization.PlayerColor;
        internal readonly Vector3 Point = point;
        internal readonly Vector3 Normal = normal;
        internal readonly Vector3 Pointing = pointing;
        internal readonly float Since = Time.time;
        internal GameObject? Marker;
        internal bool? Missed;
        internal PingHintView? View;
        internal PingHand? Hand;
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
            Vector3 point = marker.transform.position;
            pings[character] = new Ping(
                character, character.characterName ?? "", point,
                marker.GetComponent<PointPing>().hitNormal, (point - character.Head).normalized)
            {
                Marker = marker,
            };
        }
    }

    private void FindPretendPing(Camera camera)
    {
        if (!config.Preview.Value || !PreviewStage.HasPings)
        {
            Remove(pretend);
            pretend = null;
            return;
        }

        bool tour = PreviewStage.Scene == PreviewScene.Tour;
        // Negative, so the first ping of a scene is never the one the tour had last.
        int number = tour
            ? PretendPing.NumberAt(Time.time)
            : -2 - 1000 * PreviewStage.Run - (int)(PreviewStage.Age / PretendScene.PingEvery);
        if (number == pretendNumber)
        {
            return;
        }

        pretendNumber = number;
        Remove(pretend);
        pretend = null;
        (Vector3 right, Vector3 forward) = LevelAxes(camera);
        foreach ((float toRight, float up, float ahead) in PretendPing.Ways(tour ? number : (int)(PreviewStage.Age / PretendScene.PingEvery)))
        {
            Vector3 way = right * toRight + Vector3.up * up + forward * ahead;
            // The same surfaces that the game lets players ping.
            if (Physics.Raycast(
                camera.transform.position, way, out RaycastHit hit, PretendReach,
                HelperFunctions.GetMask(HelperFunctions.LayerType.TerrainMap)))
            {
                string name = tour ? PretendFriend.ClimberName : PretendScene.Name(0);
                pretend = new Ping(
                    Character.localCharacter, name, hit.point, hit.normal, way,
                    PretendScout.SkinOf(tour ? 1 : 0));
                return;
            }
        }
    }

    private void Show(Ping ping, Canvas canvas, Camera camera)
    {
        // Gone with the old scene.
        if (ping.Character == null)
        {
            Remove(ping);
            return;
        }

        Vector3 screen = camera.WorldToScreenPoint(ping.Point);
        bool inView = PingRules.IsInView(
            new ScreenSpot(screen.x, screen.y, screen.z), camera.pixelWidth, camera.pixelHeight);
        ping.Missed ??= !inView;

        float age = Time.time - ping.Since;
        if (!PingRules.ShowsHint(ping.Missed.Value, age))
        {
            Remove(ping);
            return;
        }

        if (ping.Hand == null && PingRules.NeedsHand(hasMarker: ping.Marker != null, inView))
        {
            ping.Hand = PingHand.Create(ping.Character, ping.Point, ping.Normal, ping.Pointing);
        }
        if (ping.Hand != null)
        {
            ping.Hand.Face(camera);
        }

        float scale = config.Scale.Value * PingRules.Pop(age);
        (float X, float Y) spot = (screen.x, screen.y + camera.pixelHeight * HandHeight);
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
        if (ping == null)
        {
            return;
        }
        if (ping.View != null)
        {
            Destroy(ping.View.gameObject);
            ping.View = null;
        }
        if (ping.Hand != null)
        {
            Destroy(ping.Hand.gameObject);
            ping.Hand = null;
        }
    }
}
