using System;

namespace FriendsBar.FriendBars;

public enum PointerShape
{
    /// <summary>Points up until it's turned.</summary>
    Arrow,

    /// <summary>Two stacked signs for straight up.</summary>
    Chevrons,

    /// <summary>Small sign in front of a height.</summary>
    Triangle,
}

/// <summary>
/// White icons with a dark outline, worked out pixel by pixel. The game's font may not have arrows.
/// </summary>
public static class PointerShapes
{
    private const float Outline = 0.13f;

    // Corners in a square from -1 to 1, where y points up.
    private static readonly (float X, float Y)[] Arrow =
        [(0f, 0.8f), (0.6f, -0.7f), (0f, -0.35f), (-0.6f, -0.7f)];

    private static readonly (float X, float Y)[] Triangle =
        [(0f, 0.65f), (0.7f, -0.55f), (-0.7f, -0.55f)];

    private static readonly (float X, float Y)[] UpperChevron = Chevron(top: 0.8f);
    private static readonly (float X, float Y)[] LowerChevron = Chevron(top: 0.1f);

    /// <param name="x">Column, from the left.</param>
    /// <param name="y">Row, from the bottom.</param>
    /// <param name="size">Width and height of the whole icon in pixels.</param>
    public static (float Brightness, float Alpha) Pixel(PointerShape shape, int x, int y, int size)
    {
        float px = (x + 0.5f) / size * 2f - 1f;
        float py = (y + 0.5f) / size * 2f - 1f;
        float distance = shape switch
        {
            PointerShape.Arrow => Distance(Arrow, px, py),
            PointerShape.Triangle => Distance(Triangle, px, py),
            _ => Math.Min(Distance(UpperChevron, px, py), Distance(LowerChevron, px, py)),
        };

        // Edges fade over one pixel, so they look smooth.
        float pixel = 2f / size;
        return (Coverage(distance, pixel), Coverage(distance - Outline, pixel));
    }

    private static (float X, float Y)[] Chevron(float top) =>
    [
        (0f, top), (0.7f, top - 0.6f), (0.7f, top - 0.9f),
        (0f, top - 0.3f), (-0.7f, top - 0.9f), (-0.7f, top - 0.6f),
    ];

    private static float Coverage(float distance, float pixel) =>
        Math.Max(0f, Math.Min(1f, 0.5f - distance / pixel));

    /// <summary>Distance to the shape's edge. Negative means inside.</summary>
    private static float Distance((float X, float Y)[] corners, float x, float y)
    {
        float nearest = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
        {
            (float ax, float ay) = corners[j];
            (float bx, float by) = corners[i];
            float edgeX = bx - ax;
            float edgeY = by - ay;
            float along = ((x - ax) * edgeX + (y - ay) * edgeY) / (edgeX * edgeX + edgeY * edgeY);
            along = Math.Max(0f, Math.Min(1f, along));
            float offX = x - ax - along * edgeX;
            float offY = y - ay - along * edgeY;
            nearest = Math.Min(nearest, offX * offX + offY * offY);

            if (ay > y != by > y && x < edgeX * (y - ay) / edgeY + ax)
            {
                inside = !inside;
            }
        }
        float distance = (float)Math.Sqrt(nearest);
        return inside ? -distance : distance;
    }
}
