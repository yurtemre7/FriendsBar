using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendsBar.FriendBars;

/// <summary>An arrow with a friend's name and the distance to what they pinged.</summary>
internal sealed class PingHintView : MonoBehaviour
{
    internal const float Width = 500f;
    internal const float Height = 170f;

    private const float ArrowSize = 110f;
    private const float TextRow = -142f;

    private RectTransform rect = null!;
    private CanvasGroup group = null!;
    private Image arrow = null!;
    private TextMeshProUGUI label = null!;

    internal static PingHintView Create(Transform canvas)
    {
        var root = new GameObject("FriendsBar ping hint", typeof(RectTransform));
        root.transform.SetParent(canvas, worldPositionStays: false);
        // Drawn first, so the game's own HUD and menus stay on top.
        root.transform.SetAsFirstSibling();
        PingHintView view = root.AddComponent<PingHintView>();
        view.Build();
        return view;
    }

    private void Build()
    {
        rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(Width, Height);
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var icon = new GameObject("Arrow", typeof(RectTransform));
        icon.transform.SetParent(transform, worldPositionStays: false);
        arrow = icon.AddComponent<Image>();
        arrow.sprite = WhereaboutsView.Icon(PointerShape.Arrow);
        arrow.raycastTarget = false;
        RectTransform iconRect = arrow.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(0f, -ArrowSize / 2f);
        iconRect.sizeDelta = new Vector2(ArrowSize, ArrowSize);

        label = FriendBar.CreateRowText(
            "Name and distance", transform, new Vector2(0f, TextRow), Width, maxSize: 44f,
            TextAlignmentOptions.Center);
    }

    /// <param name="point">Relative to the canvas pivot.</param>
    /// <param name="angle">Clockwise from up. Null when the arrow stands on the pinged spot itself.</param>
    internal void Show(
        Vector2 canvasPivot, Vector2 point, float? angle, string text, Color color, float scale, float alpha)
    {
        rect.anchorMin = rect.anchorMax = canvasPivot;
        rect.pivot = new Vector2(0.5f, angle == null ? 0f : 0.5f);
        rect.anchoredPosition = point;
        rect.localScale = new Vector3(scale, scale, 1f);
        // On the spot the name goes above the arrow, so that the arrow's tip touches the spot.
        float iconY = angle == null ? ArrowSize / 2f - Height : -ArrowSize / 2f;
        arrow.rectTransform.anchoredPosition = new Vector2(0f, iconY);
        label.rectTransform.anchoredPosition = new Vector2(0f, angle == null ? -Height - TextRow : TextRow);
        // Unity turns counterclockwise.
        arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(angle ?? 180f));
        arrow.color = color;
        label.text = text;
        group.alpha = alpha;
    }
}
