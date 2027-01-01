using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>Decides which friends get a bar and where it goes. Only reads game state.</summary>
internal sealed class FriendBarsController : MonoBehaviour
{
    // In canvas units a second. Quick, but not a jump.
    private const float ListSpeed = 400f;

    // Leaves room for the game's name tag below the bars.
    private const float OverheadGap = 45f;

    private readonly Dictionary<IFriend, FriendBar> cornerBars = [];
    private readonly Dictionary<IFriend, FriendBar> overheadBars = [];
    private readonly List<IFriend> listed = [];
    private readonly StateWatch<IFriend> states = new();
    private readonly FailureLimit failures = new();
    private readonly OwnBarNumbers ownNumbers = new();
    private readonly HelpLineControl helpLine = new();
    private readonly AlertSound alertSound = new();

    private readonly List<PretendFigure> pretendFriends =
        Enumerable.Range(0, PretendScene.Friends).Select(index => new PretendFigure(index)).ToList();

    private FriendBarsConfig config = null!;
    private float listMoved;
    private int previewRun;
    private bool toldFall;

    internal static void Launch(FriendBarsConfig config)
    {
        var host = new GameObject("FriendsBar friend bars") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(host);
        host.AddComponent<FriendBarsController>().config = config;
        HoverWeight.AddTo(host, config);
        ClimbWatcher.AddTo(host, config);
    }

    // After the game has moved characters and the camera, so bars above heads don't lag behind.
    private void LateUpdate()
    {
        if (UnityInput.Current.GetKeyDown(config.SwitchKey.Value))
        {
            config.Placement.Value = BarRules.Next(config.Placement.Value);
        }

        if (failures.Blocks(Time.unscaledTime))
        {
            return;
        }

        try
        {
            UpdateBars();
        }
        catch (Exception e)
        {
            failures.Add(Time.unscaledTime);
            RemoveAll();
            Plugin.Log.LogError(
                failures.GaveUp
                    ? $"Friends' stamina bars are off until the game restarts: {e}"
                    : $"Couldn't update friends' stamina bars, trying again soon: {e}");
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

        UpdateOwnNumbers(gui.bar);
        if (config.Preview.Value)
        {
            UpdatePreview();
        }
        FindListed();
        Camera? camera = MainCamera.instance != null ? MainCamera.instance.cam : null;
        TellNews(camera);
        UpdateHelpLine(gui);
        BarPlacement placement = config.Placement.Value;
        UpdateCorner(gui.hudCanvas, camera, BarRules.ShowsCorner(placement));
        UpdateOverhead(gui.hudCanvas, camera, BarRules.ShowsOverhead(placement));
    }

    private void UpdatePreview()
    {
        PreviewStage.ReadKeys(config);
        if (previewRun != PreviewStage.Run)
        {
            previewRun = PreviewStage.Run;
            toldFall = false;
            // What changes from one scene to the next isn't news.
            states.Clear();
            helpLine.Remove();
        }

        // Real falls are measured from real scouts, so this one is made up.
        if (PreviewStage.Scene == PreviewScene.BigFall && !toldFall && PreviewStage.Age >= PretendScene.Happens)
        {
            toldFall = true;
            if (config.FallCallouts.Value)
            {
                MessageLog.Add([$"{PretendScene.Name(2)} fell {PretendScene.FallMetres} m"]);
            }
        }
    }

    private void UpdateOwnNumbers(StaminaBar bar)
    {
        Character watched = Character.observedCharacter;
        if (config.OwnBarNumbers.Value && IsReady(watched))
        {
            ownNumbers.Show(bar, new RealFriend(watched).Read());
        }
        else
        {
            ownNumbers.Remove();
        }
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

        for (int i = 0; i < pretendFriends.Count; i++)
        {
            PretendFigure friend = pretendFriends[i];
            if (preview && i < PreviewStage.Friends)
            {
                friend.StandNear(Character.localCharacter);
                listed.Add(friend);
            }
            else
            {
                friend.Remove();
            }
        }

        // Keeps the order of everyone who isn't passed out.
        List<IFriend> ranked = listed.OrderBy(friend => Rescue.Rank(friend.Read().Rescue)).ToList();
        listed.Clear();
        listed.AddRange(ranked);
    }

    private void TellNews(Camera? camera)
    {
        // "40 m below you" is only true while you watch from your own body. It follows the same setting as
        // the distances in the list, because finding each other may be meant to stay a challenge.
        bool placed = config.DistanceAndDirection.Value && camera != null && Character.localCharacter.IsObserved;
        List<News> news = states.Update(Time.time, listed.Select(friend =>
        {
            FriendValues values = friend.Read();
            return (friend, values, placed ? Locate(friend, camera!) : (Whereabouts?)null);
        }));
        if (!config.Alerts.Value)
        {
            return;
        }

        MessageLog.Add(news);
        if (config.AlertSound.Value && news.Any(item => !item.Good))
        {
            alertSound.Play();
        }
    }

    private void UpdateHelpLine(GUIManager gui)
    {
        if (config.HelpLine.Value)
        {
            // You're always the one being watched while passed out, so the list has everyone else.
            helpLine.Update(gui, listed, config.Preview.Value ? pretendFriends[0].Origin : null);
        }
        else
        {
            helpLine.Remove();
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

        float room = BarRules.RoomForMessages(corner, MessageLog.Depth((RectTransform)canvas.transform));
        listMoved = Mathf.MoveTowards(listMoved, room, ListSpeed * Time.unscaledDeltaTime);

        for (int row = 0; row < listed.Count; row++)
        {
            FriendBar bar = GetOrCreate(cornerBars, listed[row], canvas);
            (float x, float y) = BarRules.CornerOffset(corner, row, FriendBar.Height * scale);
            bar.Rect.anchorMin = bar.Rect.anchorMax = bar.Rect.pivot = anchor;
            bar.Rect.anchoredPosition = new Vector2(x, y - listMoved);
            bar.Rect.localScale = new Vector3(scale, scale, 1f);
            FriendValues values = listed[row].Read();
            bar.Show(
                values, showName: true, config.Percentages.Value, config.RescueCountdown.Value,
                config.RescueAdvice.Value);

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
        float headroom = (OverheadGap + FriendBar.Height * scale) * canvas.scaleFactor;

        foreach (IFriend friend in listed)
        {
            Vector3 position = friend.TagPosition;
            float distance =
                Vector3.Distance(camera!.transform.position, position) * CharacterStats.unitsToMeters;
            FriendValues values = friend.Read();
            (float X, float Y)? spot = BarRules.OverheadSpot(
                Spot(camera, position), Spot(camera, friend.Position),
                camera.pixelWidth, camera.pixelHeight, headroom);

            if (spot is not (float x, float y)
                || !BarRules.ShowsAboveHead(distance, config.OverheadRange.Value, values.State))
            {
                // A pretend friend outlives the scene, but their bar doesn't.
                if (overheadBars.TryGetValue(friend, out FriendBar hidden) && hidden != null)
                {
                    hidden.gameObject.SetActive(false);
                }
                continue;
            }

            FriendBar bar = GetOrCreate(overheadBars, friend, canvas);
            bar.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, new Vector2(x, y), uiCamera, out Vector2 point);
            // The point is relative to the canvas pivot, wherever that is.
            bar.Rect.anchorMin = bar.Rect.anchorMax = canvasRect.pivot;
            bar.Rect.pivot = new Vector2(0.5f, 0f);
            bar.Rect.anchoredPosition = point + new Vector2(0f, OverheadGap);
            bar.Rect.localScale = new Vector3(scale, scale, 1f);
            bar.Show(
                values, showName: !friend.HasVisibleNameTag, config.Percentages.Value,
                config.RescueCountdown.Value, config.RescueAdvice.Value);
        }
    }

    private static ScreenSpot Spot(Camera camera, Vector3 position)
    {
        Vector3 screen = camera.WorldToScreenPoint(position);
        return new ScreenSpot(screen.x, screen.y, screen.z);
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
        ownNumbers.Remove();
        helpLine.Remove();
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
