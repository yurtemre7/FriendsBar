using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendsBar.FriendBars;

/// <summary>
/// A copy of the game's stamina bar that shows one friend. The game's own <see cref="StaminaBar"/>
/// always shows the observed character, so the copy keeps its visuals but not its scripts.
/// </summary>
internal sealed class FriendBar : MonoBehaviour
{
    internal const float Width = 660f;
    internal const float Height = 172f;

    private const float TextRowHeight = 40f;
    private const float NameWidth = 340f;
    private const float PercentagesWidth = 260f;
    private const float BarsLeft = 10f;
    private const float DimmedAlpha = 0.45f;

    // The row of the extra stamina, which a passed-out friend rarely has.
    private const float AdviceRow = -146f;

    private static readonly Color UrgentColor = new(1f, 0.52f, 0.32f);

    // Below this the game hides the fill, because its rounded ends would overlap.
    private const float MinExtraWidth = 6.1f;

    private readonly struct StatusSegment(BarAffliction source, TextMeshProUGUI number)
    {
        internal readonly RectTransform Rect = source.rtf;
        internal readonly CharacterAfflictions.STATUSTYPE Type = source.afflictionType;
        internal readonly bool IsPetrify = source.isPetrify;
        internal readonly TextMeshProUGUI Number = number;
    }

    private readonly List<StatusSegment> segments = [];

    private CanvasGroup group = null!;
    private TextMeshProUGUI nameText = null!;
    private TextMeshProUGUI percentagesText = null!;
    private TextMeshProUGUI rescueText = null!;
    private TextMeshProUGUI adviceText = null!;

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

    // Only bars in the corner list get one.
    private WhereaboutsView? whereabouts;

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
        var root = new GameObject("FriendsBar friend bar", typeof(RectTransform));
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
        OwnBarNumbers.RemoveFromCopy(copy);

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
            segments.Add(new StatusSegment(status, CreateStatusNumber(status.rtf)));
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

        nameText = CreateHeaderText("Name", 0f, NameWidth, TextAlignmentOptions.Left);
        percentagesText = CreateHeaderText(
            "Percentages", NameWidth, PercentagesWidth, TextAlignmentOptions.Right);
        // In place of the percentages, but outside the bars' group, so it stays bright.
        rescueText = CreateRowText(
            "Rescue countdown", transform, new Vector2(BarsLeft + NameWidth, -TextRowHeight / 2f),
            PercentagesWidth, maxSize: 36f, TextAlignmentOptions.Right);
        adviceText = CreateRowText(
            "What helps", transform, new Vector2(BarsLeft, AdviceRow), NameWidth + PercentagesWidth,
            maxSize: 32f, TextAlignmentOptions.Right);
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
        rect.anchoredPosition = new Vector2(BarsLeft, 0f);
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

    private TextMeshProUGUI CreateHeaderText(
        string objectName, float x, float width, TextAlignmentOptions alignment)
    {
        // Inside the bars' group, so it's dimmed along with them.
        return CreateRowText(
            objectName, group.transform, new Vector2(x, -TextRowHeight / 2f), width, maxSize: 30f, alignment);
    }

    /// <param name="position">The middle of the text's left edge, from its parent's top left corner.</param>
    internal static TextMeshProUGUI CreateRowText(
        string objectName, Transform parent, Vector2 position, float width, float maxSize,
        TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = CreateText(objectName, parent, alignment);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        // Taller than its row, because text that is too tall for its box isn't drawn at full size, or at all.
        rect.sizeDelta = new Vector2(width, TextRowHeight * 2f);
        ShrinkToFit(text, maxSize);
        return text;
    }

    /// <summary>Fills its part of the bar and shrinks to fit, so neighbouring numbers never overlap.</summary>
    internal static TextMeshProUGUI CreateStatusNumber(RectTransform segment)
    {
        TextMeshProUGUI text = CreateText("Number", segment, TextAlignmentOptions.Center);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 8f);
        ShrinkToFit(text, maxSize: 24f);
        return text;
    }

    private static void ShrinkToFit(TextMeshProUGUI text, float maxSize)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = 12f;
        text.fontSizeMax = maxSize;
        // Ellipsis would drop the whole line when the font is taller than the box.
        text.overflowMode = TextOverflowModes.Overflow;
    }

    /// <summary>A copy of the game's name tag text, so it has the game's font and outline.</summary>
    private static TextMeshProUGUI CreateText(string objectName, Transform parent, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI template = GUIManager.instance.playerNames.playerNameText[0].text;
        TextMeshProUGUI text = Instantiate(template, parent, worldPositionStays: false);
        text.name = objectName;
        text.gameObject.SetActive(true);
        text.rectTransform.localScale = Vector3.one;
        text.enabled = true;
        text.color = Color.white;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        // Player names are other people's text, so tags in them must not be applied.
        text.richText = false;
        text.text = "";
        return text;
    }

    internal void Show(
        FriendValues values, bool showName, bool showPercentages, bool showRescue, bool showAdvice)
    {
        group.alpha = values.State == FriendState.Dead ? DimmedAlpha : 1f;
        nameText.enabled = showName;
        nameText.text = BarRules.Label(values.Name, values.State);
        Rescue? rescue = showRescue ? values.Rescue : null;
        rescueText.enabled = rescue != null;
        rescueText.text = rescue?.Text ?? "";
        rescueText.color = rescue is { Urgent: true } ? UrgentColor : Color.white;
        adviceText.enabled = showAdvice && values.Rescue != null;
        adviceText.text = values.Rescue?.Advice(values.StatusSum) ?? "";
        percentagesText.enabled = showPercentages && rescue == null;
        percentagesText.text = BarRules.Percentages(
            values.Stamina, values.MaxStamina, values.Extra, values.State);

        float blend = snapToValues ? 1f : Mathf.Min(1f, Time.deltaTime * 10f);
        snapToValues = false;

        float barWidth = fullBar.sizeDelta.x;
        SetFill(stamina, BarRules.FillWidth(values.Stamina, barWidth, staminaOffset), blend);
        SetFill(maxStamina, BarRules.FillWidth(values.MaxStamina, barWidth, staminaOffset), blend);

        float statusSum = values.StatusSum;
        SetWidth(outline, BarRules.OutlineWidth(statusSum, barWidth));
        overflowLine.gameObject.SetActive(statusSum > 1.005f);

        foreach (StatusSegment segment in segments)
        {
            float amount = segment.IsPetrify ? values.Petrify : values.Statuses[(int)segment.Type];
            float width = BarRules.StatusWidth(amount, barWidth, minStatusWidth);
            segment.Rect.gameObject.SetActive(width > 0f);
            segment.Number.enabled = showPercentages;
            segment.Number.text = BarRules.StatusNumber(amount);
            SetWidth(segment.Rect, width == 0f ? 0f : Mathf.Lerp(segment.Rect.sizeDelta.x, width, blend));
        }

        ShowExtra(values.Extra * barWidth, barWidth, values.Petrify > 0.01f, blend);

        shield.SetActive(values.Shielded);
        campfire.SetActive(values.SafeFromHunger);
    }

    /// <summary>
    /// Kept outside the bars' group, so it stays bright for a passed-out friend who needs to be found.
    /// </summary>
    /// <param name="friend">Null hides it.</param>
    internal void ShowWhereabouts(Whereabouts? friend, bool leftOfBar)
    {
        if (friend is Whereabouts known)
        {
            whereabouts = whereabouts != null ? whereabouts : WhereaboutsView.Create(transform);
            whereabouts.gameObject.SetActive(true);
            whereabouts.Show(known, leftOfBar);
        }
        else if (whereabouts != null)
        {
            whereabouts.gameObject.SetActive(false);
        }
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
