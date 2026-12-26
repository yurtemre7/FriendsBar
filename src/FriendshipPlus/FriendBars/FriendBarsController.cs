using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using UnityEngine;

namespace FriendshipPlus.FriendBars;

/// <summary>Decides which friends get a bar and where it goes. Only reads game state.</summary>
internal sealed class FriendBarsController : MonoBehaviour
{
    private const int MaxFailures = 3;
    private const float RetryDelay = 5f;

    // Leaves room for the game's name tag below the bars.
    private const float OverheadGap = 45f;

    private readonly Dictionary<Character, FriendBar> cornerBars = [];
    private readonly Dictionary<Character, FriendBar> overheadBars = [];
    private readonly List<Character> listed = [];

    private FriendBarsConfig config = null!;
    private int failures;
    private float retryAt;

    internal static void Launch(FriendBarsConfig config)
    {
        var host = new GameObject("FriendshipPlus friend bars") { hideFlags = HideFlags.HideAndDontSave };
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
            Clear(cornerBars);
            Clear(overheadBars);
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
            Clear(cornerBars);
            Clear(overheadBars);
            return;
        }

        FindListed();
        BarPlacement placement = config.Placement.Value;
        UpdateCorner(gui.hudCanvas, BarRules.ShowsCorner(placement));
        UpdateOverhead(gui.hudCanvas, BarRules.ShowsOverhead(placement));
    }

    private void FindListed()
    {
        listed.Clear();
        foreach (Character character in PlayerHandler.GetAllPlayerCharacters())
        {
            if (character != null
                && IsReady(character)
                && BarRules.IsListed(character.IsLocal, character.IsObserved, config.Preview.Value))
            {
                listed.Add(character);
            }
        }
        listed.Sort((a, b) => a.photonView.OwnerActorNr.CompareTo(b.photonView.OwnerActorNr));
    }

    /// <summary>
    /// Someone who is still joining has no status values yet. The game's own IsInitialized also waits
    /// for the scout report, which may not start before the climb.
    /// </summary>
    private static bool IsReady(Character character) =>
        character._refsInitialized && character.refs.afflictions.currentStatuses != null;

    private void UpdateCorner(Canvas canvas, bool visible)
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
            bar.Show(listed[row], showName: true, config.Percentages.Value);
        }
    }

    private void UpdateOverhead(Canvas canvas, bool visible)
    {
        Camera? camera = MainCamera.instance != null ? MainCamera.instance.cam : null;
        visible &= camera != null;
        RemoveUnlisted(overheadBars, visible);
        if (!visible)
        {
            return;
        }

        var canvasRect = (RectTransform)canvas.transform;
        Camera? uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        float scale = config.Scale.Value;

        foreach (Character character in listed)
        {
            Vector3 position = TagPosition(character);
            Vector3 screen = camera!.WorldToScreenPoint(position);
            float distance = Vector3.Distance(camera.transform.position, position);
            FriendState state = BarRules.StateOf(
                character.data.dead, character.data.passedOut || character.data.fullyPassedOut);

            if (!BarRules.ShowsAboveHead(distance, screen.z, config.OverheadRange.Value, state))
            {
                if (overheadBars.TryGetValue(character, out FriendBar hidden))
                {
                    hidden.gameObject.SetActive(false);
                }
                continue;
            }

            FriendBar bar = GetOrCreate(overheadBars, character, canvas);
            bar.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCamera, out Vector2 point);
            // The point is relative to the canvas pivot, wherever that is.
            bar.Rect.anchorMin = bar.Rect.anchorMax = canvasRect.pivot;
            bar.Rect.pivot = new Vector2(0.5f, 0f);
            bar.Rect.anchoredPosition = point + new Vector2(0f, OverheadGap);
            bar.Rect.localScale = new Vector3(scale, scale, 1f);
            bar.Show(character, showName: !HasVisibleNameTag(character), config.Percentages.Value);
        }
    }

    private static Vector3 TagPosition(Character character)
    {
        IsLookedAt tag = character.GetComponentInChildren<IsLookedAt>(includeInactive: true);
        return tag != null && tag.playerNamePos != null
            ? tag.playerNamePos.position
            : character.Head + Vector3.up;
    }

    /// <summary>Up close the game already shows the name, so the bar doesn't repeat it.</summary>
    private static bool HasVisibleNameTag(Character character) =>
        GUIManager.instance.playerNames.playerNameText.Any(tag =>
            tag != null
            && tag.gameObject.activeSelf
            && tag.characterInteractable != null
            && tag.characterInteractable.character == character);

    private static FriendBar GetOrCreate(Dictionary<Character, FriendBar> bars, Character character, Canvas canvas)
    {
        // A scene change destroys the canvas and the bars with it.
        if (bars.TryGetValue(character, out FriendBar bar) && bar != null)
        {
            return bar;
        }

        bar = FriendBar.Create(canvas.transform);
        // Drawn first, so the game's own HUD and menus stay on top.
        bar.transform.SetAsFirstSibling();
        bars[character] = bar;
        return bar;
    }

    private void RemoveUnlisted(Dictionary<Character, FriendBar> bars, bool visible)
    {
        if (bars.Count == 0)
        {
            return;
        }

        foreach (Character character in bars.Keys.Where(c => !visible || !listed.Contains(c)).ToList())
        {
            if (bars[character] != null)
            {
                Destroy(bars[character].gameObject);
            }
            bars.Remove(character);
        }
    }

    private static void Clear(Dictionary<Character, FriendBar> bars)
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
