using System;

namespace FriendsBar.FriendBars;

public enum BarPlacement
{
    Off,
    Corner,
    Overhead,
    Both,
}

public enum ScreenCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>From best to worst.</summary>
public enum FriendState
{
    Fine,
    PassedOut,
    Dead,
}

/// <summary>A place on the screen in pixels, from the bottom left corner.</summary>
/// <param name="Depth">Distance in front of the camera. Negative means behind it.</param>
public readonly record struct ScreenSpot(float X, float Y, float Depth);

/// <summary>
/// The rules for friends' bars that need neither Unity nor the game, so they can be unit tested.
/// </summary>
public static class BarRules
{
    private const float SideMargin = 30f;
    private const float TopMargin = 30f;
    private const float MessagesGap = 10f;

    // The game's own bar and inventory sit along the bottom edge.
    private const float BottomMargin = 260f;

    public static BarPlacement Next(BarPlacement placement) => placement switch
    {
        BarPlacement.Corner => BarPlacement.Overhead,
        BarPlacement.Overhead => BarPlacement.Both,
        BarPlacement.Both => BarPlacement.Off,
        _ => BarPlacement.Corner,
    };

    public static bool ShowsCorner(BarPlacement placement) =>
        placement is BarPlacement.Corner or BarPlacement.Both;

    public static bool ShowsOverhead(BarPlacement placement) =>
        placement is BarPlacement.Overhead or BarPlacement.Both;

    /// <summary>The observed player is left out because the game's main bar already shows them.</summary>
    public static bool IsListed(bool isLocal, bool isObserved) => !isLocal && !isObserved;

    public static FriendState StateOf(bool dead, bool passedOut) =>
        dead ? FriendState.Dead : passedOut ? FriendState.PassedOut : FriendState.Fine;

    public static string Label(string name, FriendState state) => state switch
    {
        FriendState.PassedOut => $"{name} (passed out)",
        FriendState.Dead => $"{name} (dead)",
        _ => name,
    };

    /// <summary>The game's message list applies formatting tags, and names are other people's text.</summary>
    public static string WithoutTags(string name) => name.Replace("<", "").Replace(">", "");

    /// <summary>
    /// Everything is a share of the whole bar. Once effects take up part of it, the most stamina the
    /// friend can have is shown too, as in "64 / 80%".
    /// </summary>
    public static string Percentages(float stamina, float maxStamina, float extra, FriendState state)
    {
        if (state == FriendState.Dead)
        {
            return "";
        }

        int current = Percent(stamina);
        int most = Percent(maxStamina);
        int bonus = Percent(extra);
        string text = most < 100 ? $"{current} / {most}%" : $"{current}%";
        return bonus > 0 ? $"{text}  +{bonus}%" : text;
    }

    /// <summary>Shown inside a status's own part of the bar, which is too narrow for a percent sign.</summary>
    public static string StatusNumber(float amount) => $"{Percent(amount)}";

    private static int Percent(float amount) =>
        (int)Math.Round(Math.Max(0f, amount) * 100f, MidpointRounding.AwayFromZero);

    public static bool ShowsAboveHead(float distance, float range, FriendState state) =>
        state != FriendState.Dead && distance <= range;

    /// <summary>
    /// Where a bar belongs: at the name tag, or lower on the friend while the bar would otherwise be cut
    /// off by the top of the screen. That happens up close and when looking down at someone.
    /// </summary>
    /// <param name="headroom">What the bar takes up above its spot, in pixels.</param>
    /// <returns>Null when the friend is behind the camera.</returns>
    public static (float X, float Y)? OverheadSpot(
        ScreenSpot tag, ScreenSpot body, float width, float height, float headroom)
    {
        float highest = height - headroom;
        bool tagInFront = tag.Depth > 0f;
        bool bodyInView = body.Depth > 0f
            && body.X >= 0f && body.X <= width
            && body.Y >= 0f && body.Y <= height;

        if (!bodyInView || (tagInFront && tag.Y <= highest))
        {
            return tagInFront ? (tag.X, tag.Y) : null;
        }

        if (body.Y >= highest)
        {
            return (body.X, highest);
        }

        // Where the line from body to tag crosses the highest row. Pixels times depth change evenly along
        // that line, even when the tag is behind the camera.
        float below = (highest - body.Y) * body.Depth;
        float above = (tag.Y - highest) * tag.Depth;
        float share = below / (below + above);
        float depth = body.Depth + share * (tag.Depth - body.Depth);
        if (!(share >= 0f && share <= 1f && depth > 0f))
        {
            // The tag passes the camera without crossing that row.
            return (body.X, body.Y);
        }

        float x = body.X * body.Depth + share * (tag.X * tag.Depth - body.X * body.Depth);
        return (x / depth, highest);
    }

    public static float FillWidth(float amount, float barWidth, float offset) =>
        Math.Max(0f, amount * barWidth + offset);

    /// <summary>Zero means the status should be hidden.</summary>
    public static float StatusWidth(float amount, float barWidth, float minimum) =>
        amount > 0.01f ? Math.Max(minimum, amount * barWidth) : 0f;

    public static float OutlineWidth(float statusSum, float barWidth) =>
        14f + Math.Max(1f, statusSum) * barWidth;

    public static float ExtraOutlineWidth(float extraWidth, float barWidth, bool petrified) =>
        Math.Max(20f, (petrified ? barWidth : extraWidth) + 12f);

    /// <summary>
    /// How far the list moves down to stay clear of the game's messages, which are in the top left corner too.
    /// </summary>
    /// <param name="messagesDepth">From the top of the screen to the end of the last message, or 0.</param>
    public static float RoomForMessages(ScreenCorner corner, float messagesDepth) =>
        corner == ScreenCorner.TopLeft && messagesDepth > 0f
            ? Math.Max(0f, messagesDepth + MessagesGap - TopMargin)
            : 0f;

    /// <summary>Offset of a row from its screen corner, in canvas units.</summary>
    public static (float X, float Y) CornerOffset(ScreenCorner corner, int row, float rowHeight)
    {
        bool left = corner is ScreenCorner.TopLeft or ScreenCorner.BottomLeft;
        bool top = corner is ScreenCorner.TopLeft or ScreenCorner.TopRight;
        float stacked = row * rowHeight;
        return (left ? SideMargin : -SideMargin, top ? -TopMargin - stacked : BottomMargin + stacked);
    }
}
