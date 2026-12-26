using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendshipPlus.FriendBars;

/// <summary>
/// A copy of the game's stamina bar that shows one friend. The game's own <see cref="StaminaBar"/>
/// always shows the observed character, so the copy keeps its visuals but not its scripts.
/// </summary>
internal sealed class FriendBar : MonoBehaviour
{
    internal const float Width = 660f;
    internal const float Height = 172f;

    private const float NameHeight = 40f;
    private const float DimmedAlpha = 0.45f;

    // Below this the game hides the fill, because its rounded ends would overlap.
    private const float MinExtraWidth = 6.1f;

    private readonly struct StatusSegment(BarAffliction source)
    {
        internal readonly RectTransform Rect = source.rtf;
        internal readonly CharacterAfflictions.STATUSTYPE Type = source.afflictionType;
        internal readonly bool IsPetrify = source.isPetrify;
    }

    private readonly List<StatusSegment> segments = [];

    private CanvasGroup group = null!;
    private TextMeshProUGUI nameText = null!;

    private RectTransform fullBar = null!;
    private RectTransform stamina = null!;
    private RectTransform maxStamina = null!;
    private RectTransform outline = null!;
    private RectTransform overflowLine = null!;
    private RectTransform extraBar = null!;
    private RectTransform extraStamina = null!;
    private RectTransform extraOutline = null!;
    private GameObject extraIcon = null!;
    private GameObject shield = null!;
    private GameObject campfire = null!;

    private float staminaOffset;
    private float minStaminaWidth;
    private float minStatusWidth;
    private bool snapToValues = true;

    internal RectTransform Rect { get; private set; } = null!;

    /// <exception cref="InvalidOperationException">The game's bar doesn't look as expected.</exception>
    internal static FriendBar Create(Transform parent)
    {
        StaminaBar original = GUIManager.instance.bar;
        Transform originalGroup = original.transform.parent;

        // Inactive until it's finished, so none of the game's scripts run on the copy.
        var root = new GameObject("FriendshipPlus friend bar", typeof(RectTransform));
        root.SetActive(false);
        try
        {
            root.transform.SetParent(parent, worldPositionStays: false);
            GameObject copy = Instantiate(originalGroup.gameObject, root.transform, worldPositionStays: false);
            FriendBar bar = root.AddComponent<FriendBar>();
            bar.Adopt(copy);
            root.SetActive(true);
            return bar;
        }
        catch
        {
            Destroy(root);
            throw;
        }
    }

    private void Adopt(GameObject copy)
    {
        Rect = (RectTransform)transform;
        Rect.sizeDelta = new Vector2(Width, Height);

        StaminaBar source = copy.GetComponentInChildren<StaminaBar>(includeInactive: true);
        if (source == null || !source.extraBar.IsChildOf(copy.transform))
        {
            throw new InvalidOperationException("The game's stamina bar has a different structure than expected.");
        }

        fullBar = source.fullBar;
        stamina = source.staminaBar;
        maxStamina = source.maxStaminaBar;
        outline = source.staminaBarOutline;
        overflowLine = source.staminaBarOutlineOverflowBar;
        extraBar = source.extraBar;
        extraStamina = source.extraBarStamina;
        extraOutline = source.extraBarOutline;
        extraIcon = source.extraStaminaIcon.gameObject;
        shield = source.shield;
        campfire = source.campfire;
        staminaOffset = source.staminaBarOffset;
        minStaminaWidth = source.minStaminaBarWidth;
        minStatusWidth = source.minAfflictionWidth;

        // The copy may have been taken in the middle of one of the game's animations.
        source.backing.color = source.defaultBackingColor;
        source.rainbowStamina.enabled = false;
        source.staminaGlow.enabled = false;
        source.extraStaminaGlow.enabled = false;
        source.moraleBoostAnimator.gameObject.SetActive(false);

        foreach (BarAffliction status in copy.GetComponentsInChildren<BarAffliction>(includeInactive: true))
        {
            segments.Add(new StatusSegment(status));
            status.icon.transform.localScale = Vector3.one;
            DestroyImmediate(status);
        }

        PlaceBars(copy, (RectTransform)source.transform);
        DestroyImmediate(source);

        group = copy.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = copy.AddComponent<CanvasGroup>();
        }
        group.blocksRaycasts = false;
        group.interactable = false;

        nameText = CreateNameText();
    }

    /// <summary>
    /// The game moves its bar down while there is no extra stamina. Fixed places keep rows from jumping.
    /// </summary>
    private void PlaceBars(GameObject copy, RectTransform mainBar)
    {
        if (copy.TryGetComponent(out LayoutGroup layout))
        {
            DestroyImmediate(layout);
        }

        var rect = (RectTransform)copy.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(10f, 0f);
        rect.localScale = Vector3.one;

        Place(mainBar, new Vector2(fullBar.sizeDelta.x, 45f), -94f);
        Place(extraBar, new Vector2(45f, 45f), -146f);
    }

    private static void Place(RectTransform rect, Vector2 size, float y)
    {
        if (rect.TryGetComponent(out ContentSizeFitter fitter))
        {
            DestroyImmediate(fitter);
        }
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0f, y);
    }

    private TextMeshProUGUI CreateNameText()
    {
        TextMeshProUGUI template = GUIManager.instance.playerNames.playerNameText[0].text;

        var textObject = new GameObject("Name", typeof(RectTransform));
        // Inside the copy, so it's dimmed along with the bars.
        textObject.transform.SetParent(group.transform, worldPositionStays: false);

        var rect = (RectTransform)textObject.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(Width, NameHeight);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = template.font;
        text.fontSharedMaterial = template.fontSharedMaterial;
        text.fontSize = 34f;
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        // Player names are other people's text, so tags in them must not be applied.
        text.richText = false;
        return text;
    }

    internal void Show(Character character, bool showName)
    {
        CharacterData data = character.data;
        CharacterAfflictions afflictions = character.refs.afflictions;
        FriendState state = BarRules.StateOf(data.dead, data.passedOut || data.fullyPassedOut);

        group.alpha = state == FriendState.Fine ? 1f : DimmedAlpha;
        nameText.enabled = showName;
        nameText.text = BarRules.Label(character.characterName, state);

        float blend = snapToValues ? 1f : Mathf.Min(1f, Time.deltaTime * 10f);
        snapToValues = false;

        float barWidth = fullBar.sizeDelta.x;
        SetFill(stamina, BarRules.FillWidth(data.currentStamina, barWidth, staminaOffset), blend);
        SetFill(maxStamina, BarRules.FillWidth(character.GetMaxStamina(), barWidth, staminaOffset), blend);

        float statusSum = afflictions.statusSum;
        SetWidth(outline, BarRules.OutlineWidth(statusSum, barWidth));
        overflowLine.gameObject.SetActive(statusSum > 1.005f);

        float petrify = data.petrifyAmount / 100f;
        foreach (StatusSegment segment in segments)
        {
            float amount = segment.IsPetrify ? petrify : afflictions.GetCurrentStatus(segment.Type);
            float width = BarRules.StatusWidth(amount, barWidth, minStatusWidth);
            segment.Rect.gameObject.SetActive(width > 0f);
            SetWidth(segment.Rect, width == 0f ? 0f : Mathf.Lerp(segment.Rect.sizeDelta.x, width, blend));
        }

        ShowExtra(data.extraStamina * barWidth, barWidth, petrify > 0.01f, blend);

        shield.SetActive(data.isInvincible);
        campfire.SetActive(!afflictions.canGetHungry);
    }

    private void ShowExtra(float target, float barWidth, bool petrified, float blend)
    {
        float width = Mathf.Lerp(extraStamina.sizeDelta.x, Mathf.Max(0f, target), blend);
        SetWidth(extraStamina, width);
        SetWidth(extraOutline, BarRules.ExtraOutlineWidth(width, barWidth, petrified));

        bool hasFill = width > MinExtraWidth;
        extraStamina.gameObject.SetActive(hasFill);
        extraIcon.SetActive(hasFill);
        extraBar.gameObject.SetActive(hasFill || petrified);
    }

    private void SetFill(RectTransform rect, float target, float blend)
    {
        float width = Mathf.Lerp(rect.sizeDelta.x, target, blend);
        SetWidth(rect, width);
        rect.gameObject.SetActive(width > minStaminaWidth);
    }

    private static void SetWidth(RectTransform rect, float width) =>
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
}
