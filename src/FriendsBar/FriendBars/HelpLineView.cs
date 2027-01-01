using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendsBar.FriendBars;

/// <summary>The line below the game's own timer while you're passed out.</summary>
internal sealed class HelpLineView : MonoBehaviour
{
    private const float Width = 900f;
    private const float Height = 110f;

    // From the middle of the game's timer to the middle of each row.
    private const float BelowTimer = 53f;
    private const float NextRow = 36f;

    private const float IconSize = 34f;
    private const float IconGap = 10f;

    private static readonly Color HopefulColor = new(0.65f, 0.94f, 0.29f);

    private RectTransform rect = null!;
    private TextMeshProUGUI heading = null!;
    private TextMeshProUGUI line = null!;
    private TextMeshProUGUI detail = null!;
    private Image closer = null!;

    /// <param name="timer">The game's own timer. The line keeps its place below it, even while it's hidden.</param>
    internal static HelpLineView Create(RectTransform timer)
    {
        var root = new GameObject("FriendsBar help line", typeof(RectTransform));
        root.transform.SetParent(timer.parent, worldPositionStays: false);
        // Drawn first, so the game's own HUD and menus stay on top.
        root.transform.SetAsFirstSibling();
        HelpLineView view = root.AddComponent<HelpLineView>();
        view.Build(timer);
        return view;
    }

    private void Build(RectTransform timer)
    {
        rect = (RectTransform)transform;
        rect.anchorMin = timer.anchorMin;
        rect.anchorMax = timer.anchorMax;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(Width, Height);
        rect.anchoredPosition = timer.anchoredPosition;

        // Takes the place of the game's timer in Preview, because you aren't really passed out then.
        heading = CreateRow("Preview", 0f, maxSize: 26f);
        line = CreateRow("Who can help", -BelowTimer, maxSize: 38f);
        detail = CreateRow("Your time", -BelowTimer - NextRow, maxSize: 26f);

        var icon = new GameObject("Getting closer", typeof(RectTransform));
        icon.transform.SetParent(transform, worldPositionStays: false);
        closer = icon.AddComponent<Image>();
        closer.sprite = WhereaboutsView.Icon(PointerShape.Chevrons);
        closer.color = HopefulColor;
        closer.raycastTarget = false;
        RectTransform iconRect = closer.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(1f, 0.5f);
        iconRect.sizeDelta = new Vector2(IconSize, IconSize);
    }

    private TextMeshProUGUI CreateRow(string objectName, float y, float maxSize) =>
        FriendBar.CreateRowText(
            objectName, transform, new Vector2(0f, y), Width, maxSize, TextAlignmentOptions.Center);

    internal void Show(HelpLine help, string previewHeading)
    {
        heading.text = previewHeading;
        line.text = help.Text;
        line.color = help.Hopeful ? HopefulColor : Color.white;
        detail.text = help.Detail;

        closer.enabled = help.Kind == HelpKind.GettingCloser;
        closer.rectTransform.anchoredPosition =
            new Vector2(-line.preferredWidth / 2f - IconGap, -BelowTimer);
    }
}
