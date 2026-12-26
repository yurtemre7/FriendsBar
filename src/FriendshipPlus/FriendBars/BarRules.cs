using System;

namespace FriendshipPlus.FriendBars;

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

public enum FriendState
{
    Fine,
    PassedOut,
    Dead,
}

/// <summary>
/// The rules for friends' bars that need neither Unity nor the game, so they can be unit tested.
/// </summary>
public static class BarRules
{
    private const float SideMargin = 30f;
    private const float TopMargin = 30f;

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
    public static bool IsListed(bool isLocal, bool isObserved, bool preview) =>
        isLocal ? preview : !isObserved;

    public static FriendState StateOf(bool dead, bool passedOut) =>
        dead ? FriendState.Dead : passedOut ? FriendState.PassedOut : FriendState.Fine;

    public static string Label(string name, FriendState state) => state switch
    {
        FriendState.PassedOut => $"{name} (passed out)",
        FriendState.Dead => $"{name} (dead)",
        _ => name,
    };

    /// <summary>In an offline game the game may never set a character's name, so use the player's own.</summary>
    public static string DisplayName(string? name, string? fallback) =>
        string.IsNullOrWhiteSpace(name) ? fallback ?? "" : name!;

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

    /// <param name="depth">Distance in front of the camera. Negative means behind it.</param>
    public static bool ShowsAboveHead(float distance, float depth, float range, FriendState state) =>
        state != FriendState.Dead && depth > 0f && distance <= range;

    public static float FillWidth(float amount, float barWidth, float offset) =>
        Math.Max(0f, amount * barWidth + offset);

    /// <summary>Zero means the status should be hidden.</summary>
    public static float StatusWidth(float amount, float barWidth, float minimum) =>
        amount > 0.01f ? Math.Max(minimum, amount * barWidth) : 0f;

    public static float OutlineWidth(float statusSum, float barWidth) =>
        14f + Math.Max(1f, statusSum) * barWidth;

    public static float ExtraOutlineWidth(float extraWidth, float barWidth, bool petrified) =>
        Math.Max(20f, (petrified ? barWidth : extraWidth) + 12f);

    /// <summary>Offset of a row from its screen corner, in canvas units.</summary>
    public static (float X, float Y) CornerOffset(ScreenCorner corner, int row, float rowHeight)
    {
        bool left = corner is ScreenCorner.TopLeft or ScreenCorner.BottomLeft;
        bool top = corner is ScreenCorner.TopLeft or ScreenCorner.TopRight;
        float stacked = row * rowHeight;
        return (left ? SideMargin : -SideMargin, top ? -TopMargin - stacked : BottomMargin + stacked);
    }
}
