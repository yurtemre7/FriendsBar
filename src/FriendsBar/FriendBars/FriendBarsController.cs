using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>Decides which friends get a bar and where it goes. Only reads game state.</summary>
internal sealed class FriendBarsController : MonoBehaviour
{
    private const int MaxFailures = 3;
    private const float RetryDelay = 5f;

    // Leaves room for the game's name tag below the bars.
    private const float OverheadGap = 45f;

    private readonly Dictionary<IFriend, FriendBar> cornerBars = [];
    private readonly Dictionary<IFriend, FriendBar> overheadBars = [];
    private readonly List<IFriend> listed = [];

    private readonly List<PretendFigure> pretendFriends =
        Enumerable.Range(0, PretendFriend.Count).Select(index => new PretendFigure(index)).ToList();

    private FriendBarsConfig config = null!;
    private int failures;
    private float retryAt;

    internal static void Launch(FriendBarsConfig config)
    {
        var host = new GameObject("FriendsBar friend bars") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(host);
        host.AddComponent<FriendBarsController>().config = config;
    }

    // After the game has moved characters and the camera, so bars above heads don't lag behind.
    private void LateUpdate()
    {
        if (UnityInput.Current.GetKeyDown(config.SwitchKey.Value))
        {
            config.Placement.Value = BarRules.Next(config.Placement.Value);
        }

        if (failures >= MaxFailures || Time.unscaledTime < retryAt)
        {
            return;
        }

        try
        {
            UpdateBars();
        }
        catch (Exception e)
        {
            failures++;
            retryAt = Time.unscaledTime + RetryDelay;
            RemoveAll();
            Plugin.Log.LogError(
                failures < MaxFailures
                    ? $"Couldn't update friends' stamina bars, trying again soon: {e}"
                    : $"Friends' stamina bars are off until the game restarts: {e}");
        }
    }

    private void UpdateBars()
    {
        GUIManager gui = GUIManager.instance;
        if (gui == null || gui.hudCanvas == null || gui.bar == null || Character.localCharacter == null)
        {
            RemoveAll();
            return;
        }

        FindListed();
        BarPlacement placement = config.Placement.Value;
        Camera? camera = MainCamera.instance != null ? MainCamera.instance.cam : null;
        UpdateCorner(gui.hudCanvas, camera, BarRules.ShowsCorner(placement));
        UpdateOverhead(gui.hudCanvas, camera, BarRules.ShowsOverhead(placement));
    }

    private void FindListed()
    {
        bool preview = config.Preview.Value;
        listed.Clear();
        listed.AddRange(
            PlayerHandler.GetAllPlayerCharacters()
                .Where(character => character != null
                    && IsReady(character)
                    && BarRules.IsListed(character.IsLocal, character.IsObserved))
                .OrderBy(character => character.photonView.OwnerActorNr)
                .Select(character => new RealFriend(character)));

        foreach (PretendFigure friend in pretendFriends)
        {
            if (preview)
            {
                friend.StandNear(Character.localCharacter);
                listed.Add(friend);
            }
            else
            {
                friend.Remove();
            }
        }
    }

    /// <summary>
    /// Someone who is still joining has no status values yet. The game's own IsInitialized also waits
    /// for the scout report, which may not start before the climb.
    /// </summary>
    private static bool IsReady(Character character) =>
        character._refsInitialized && character.refs.afflictions.currentStatuses != null;

    private void UpdateCorner(Canvas canvas, Camera? camera, bool visible)
    {
        RemoveUnlisted(cornerBars, visible);
        if (!visible)
        {
            return;
        }

        ScreenCorner corner = config.Corner.Value;
        float scale = config.Scale.Value;
        var anchor = new Vector2(
            corner is ScreenCorner.TopLeft or ScreenCorner.BottomLeft ? 0f : 1f,
            corner is ScreenCorner.BottomLeft or ScreenCorner.BottomRight ? 0f : 1f);

        for (int row = 0; row < listed.Count; row++)
        {
            FriendBar bar = GetOrCreate(cornerBars, listed[row], canvas);
            (float x, float y) = BarRules.CornerOffset(corner, row, FriendBar.Height * scale);
            bar.Rect.anchorMin = bar.Rect.anchorMax = bar.Rect.pivot = anchor;
            bar.Rect.anchoredPosition = new Vector2(x, y);
            bar.Rect.localScale = new Vector3(scale, scale, 1f);
            FriendValues values = listed[row].Read();
            bar.Show(values, showName: true, config.Percentages.Value);

            bool located = config.DistanceAndDirection.Value && camera != null && values.State != FriendState.Dead;
            bar.ShowWhereabouts(
                located ? Locate(listed[row], camera!) : null,
                leftOfBar: corner is ScreenCorner.TopRight or ScreenCorner.BottomRight);
        }
    }

    /// <summary>Measured from whoever is being watched, which is you unless you're spectating.</summary>
    private static Whereabouts Locate(IFriend friend, Camera camera)
    {
        Vector3 way = friend.Position - Character.observedCharacter.VirtualCenter;
        // The camera's right side stays level even when it looks straight up or down.
        Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.Cross(right, Vector3.up);
        return Whereabouts.From(
            Vector3.Dot(way, right), way.y, Vector3.Dot(way, forward), CharacterStats.unitsToMeters);
    }

    private void UpdateOverhead(Canvas canvas, Camera? camera, bool visible)
    {
        visible &= camera != null;
        RemoveUnlisted(overheadBars, visible);
        if (!visible)
        {
            return;
        }

        var canvasRect = (RectTransform)canvas.transform;
        Camera? uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        float scale = config.Scale.Value;

        foreach (IFriend friend in listed)
        {
            Vector3 position = friend.TagPosition;
            Vector3 screen = camera!.WorldToScreenPoint(position);
            float distance =
                Vector3.Distance(camera.transform.position, position) * CharacterStats.unitsToMeters;
            FriendValues values = friend.Read();

            if (!BarRules.ShowsAboveHead(distance, screen.z, config.OverheadRange.Value, values.State))
            {
                if (overheadBars.TryGetValue(friend, out FriendBar hidden))
                {
                    hidden.gameObject.SetActive(false);
                }
                continue;
            }

            FriendBar bar = GetOrCreate(overheadBars, friend, canvas);
            bar.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCamera, out Vector2 point);
            // The point is relative to the canvas pivot, wherever that is.
            bar.Rect.anchorMin = bar.Rect.anchorMax = canvasRect.pivot;
            bar.Rect.pivot = new Vector2(0.5f, 0f);
            bar.Rect.anchoredPosition = point + new Vector2(0f, OverheadGap);
            bar.Rect.localScale = new Vector3(scale, scale, 1f);
            bar.Show(values, showName: !friend.HasVisibleNameTag, config.Percentages.Value);
        }
    }

    private static FriendBar GetOrCreate(Dictionary<IFriend, FriendBar> bars, IFriend friend, Canvas canvas)
    {
        // A scene change destroys the canvas and the bars with it.
        if (bars.TryGetValue(friend, out FriendBar bar) && bar != null)
        {
            return bar;
        }

        bar = FriendBar.Create(canvas.transform);
        // Drawn first, so the game's own HUD and menus stay on top.
        bar.transform.SetAsFirstSibling();
        bars[friend] = bar;
        return bar;
    }

    private void RemoveUnlisted(Dictionary<IFriend, FriendBar> bars, bool visible)
    {
        if (bars.Count == 0)
        {
            return;
        }

        foreach (IFriend friend in bars.Keys.Where(f => !visible || !listed.Contains(f)).ToList())
        {
            if (bars[friend] != null)
            {
                Destroy(bars[friend].gameObject);
            }
            bars.Remove(friend);
        }
    }

    private void RemoveAll()
    {
        Clear(cornerBars);
        Clear(overheadBars);
        pretendFriends.ForEach(friend => friend.Remove());
    }

    private static void Clear(Dictionary<IFriend, FriendBar> bars)
    {
        foreach (FriendBar bar in bars.Values)
        {
            if (bar != null)
            {
                Destroy(bar.gameObject);
            }
        }
        bars.Clear();
    }
}
