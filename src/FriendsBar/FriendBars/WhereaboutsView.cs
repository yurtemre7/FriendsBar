using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendsBar.FriendBars;

/// <summary>An arrow, distance and height difference beside a friend's bar.</summary>
internal sealed class WhereaboutsView : MonoBehaviour
{
    private const float Width = 190f;
    private const float ArrowSize = 60f;
    private const float TriangleSize = 26f;
    private const float TextLeft = 72f;
    private const float HeightLeft = TextLeft + TriangleSize + 4f;

    // Centred on the name and stamina rows of the bar next to it.
    private const float Middle = -62f;
    private const float DistanceRow = -46f;
    private const float HeightRow = -84f;

    private const int IconPixels = 64;

    private static readonly Dictionary<PointerShape, Sprite> Icons = [];

    private RectTransform rect = null!;
    private Image arrow = null!;
    private Image triangle = null!;
    private TextMeshProUGUI distanceText = null!;
    private TextMeshProUGUI heightText = null!;

    internal static WhereaboutsView Create(Transform bar)
    {
        var root = new GameObject("Whereabouts", typeof(RectTransform));
        root.transform.SetParent(bar, worldPositionStays: false);
        WhereaboutsView view = root.AddComponent<WhereaboutsView>();
        view.Build();
        return view;
    }

    private void Build()
    {
        rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(Width, FriendBar.Height);

        arrow = CreateIcon("Arrow", new Vector2(ArrowSize / 2f, Middle), ArrowSize);
        triangle = CreateIcon("Above or below", new Vector2(TextLeft + TriangleSize / 2f, HeightRow), TriangleSize);
        triangle.sprite = Icon(PointerShape.Triangle);
        distanceText = CreateNumber("Distance", TextLeft, DistanceRow, maxSize: 32f);
        heightText = CreateNumber("Height", HeightLeft, HeightRow, maxSize: 26f);
    }

    private Image CreateIcon(string objectName, Vector2 centre, float size)
    {
        var icon = new GameObject(objectName, typeof(RectTransform));
        icon.transform.SetParent(transform, worldPositionStays: false);
        Image image = icon.AddComponent<Image>();
        image.raycastTarget = false;
        RectTransform iconRect = image.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 1f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = centre;
        iconRect.sizeDelta = new Vector2(size, size);
        return image;
    }

    private TextMeshProUGUI CreateNumber(string objectName, float x, float y, float maxSize) =>
        FriendBar.CreateRowText(
            objectName, transform, new Vector2(x, y), Width - x, maxSize, TextAlignmentOptions.Left);

    internal void Show(Whereabouts friend, bool leftOfBar)
    {
        rect.anchoredPosition = new Vector2(leftOfBar ? -Width : FriendBar.Width, 0f);

        bool around = friend.Pointing == Pointing.Around;
        arrow.sprite = Icon(around ? PointerShape.Arrow : PointerShape.Chevrons);
        // Unity turns counterclockwise.
        arrow.rectTransform.localRotation = around
            ? Quaternion.Euler(0f, 0f, -friend.Angle)
            : Upright(friend.Pointing == Pointing.Up);

        distanceText.text = $"{friend.Distance} m";
        heightText.enabled = triangle.enabled = friend.ShowsHeight;
        heightText.text = $"{Math.Abs(friend.Height)} m";
        triangle.rectTransform.localRotation = Upright(friend.Height > 0);
    }

    private static Quaternion Upright(bool up) => Quaternion.Euler(0f, 0f, up ? 0f : 180f);

    internal static Sprite Icon(PointerShape shape)
    {
        if (Icons.TryGetValue(shape, out Sprite icon) && icon != null)
        {
            return icon;
        }

        var texture = new Texture2D(IconPixels, IconPixels, TextureFormat.RGBA32, mipChain: true)
        {
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        var pixels = new Color[IconPixels * IconPixels];
        for (int i = 0; i < pixels.Length; i++)
        {
            (float brightness, float alpha) =
                PointerShapes.Pixel(shape, i % IconPixels, i / IconPixels, IconPixels);
            pixels[i] = new Color(brightness, brightness, brightness, alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply();

        icon = Sprite.Create(
            texture, new Rect(0f, 0f, IconPixels, IconPixels), new Vector2(0.5f, 0.5f));
        icon.hideFlags = HideFlags.HideAndDontSave;
        Icons[shape] = icon;
        return icon;
    }
}
