using System;
using System.Collections.Generic;

namespace FriendsBar.FriendBars;

/// <summary>
/// The rules for hints to pings out of view. They need neither Unity nor the game, so they can be unit
/// tested.
/// </summary>
public static class PingRules
{
    /// <summary>
    /// How long a hint lasts, in seconds. The game's own marker is gone after 2, which is too short to
    /// turn around.
    /// </summary>
    public const float Lifetime = 6f;

    private const float FadeTime = 1f;
    private const float PopTime = 0.25f;
    private const float PopSize = 0.5f;

    // Shares of the screen. An oval keeps hints off the corner list, the game's own bar and the inventory.
    private const float OvalWidth = 0.84f;
    private const float OvalHeight = 0.7f;

    public static bool IsInView(ScreenSpot spot, float width, float height) =>
        spot.Depth > 0f
        && spot.X >= 0f && spot.X <= width
        && spot.Y >= 0f && spot.Y <= height;

    /// <summary>
    /// Which way to turn to see the ping, as a direction on the screen. Something behind you is to the
    /// left or right, whichever is nearer.
    /// </summary>
    /// <param name="right">Level, along the camera's right side.</param>
    /// <param name="forward">Level, the way the camera faces.</param>
    /// <param name="cameraPitch">How far the camera looks up, in degrees. Negative means down.</param>
    public static (float X, float Y) Turn(float right, float up, float forward, float cameraPitch)
    {
        double level = Math.Sqrt(right * right + forward * forward);
        double distance = Math.Sqrt(level * level + up * up);
        if (distance == 0.0)
        {
            return (0f, 1f);
        }

        // Near straight up or down, sideways means little and would swing the hint around.
        double sideways = Degrees(Math.Atan2(right, forward)) * level / distance;
        double upwards = Degrees(Math.Atan2(up, level)) - cameraPitch;
        double length = Math.Sqrt(sideways * sideways + upwards * upwards);
        return length == 0.0 ? (0f, 1f) : ((float)(sideways / length), (float)(upwards / length));
    }

    /// <summary>Clockwise in degrees from up.</summary>
    public static float Angle((float X, float Y) turn) => (float)Degrees(Math.Atan2(turn.X, turn.Y));

    /// <summary>In pixels from the bottom left corner.</summary>
    public static (float X, float Y) EdgeSpot((float X, float Y) turn, float width, float height)
    {
        float radiusX = width * OvalWidth / 2f;
        float radiusY = height * OvalHeight / 2f;
        float x = turn.X / radiusX;
        float y = turn.Y / radiusY;
        float reach = 1f / (float)Math.Sqrt(x * x + y * y);
        return (width / 2f + turn.X * reach, height / 2f + turn.Y * reach);
    }

    /// <param name="missed">Whether the ping was out of view when it appeared.</param>
    public static bool ShowsHint(bool missed, float age) => missed && age < Lifetime;

    /// <summary>Whether to add a hand to the spot. It starts moving when it's added.</summary>
    /// <param name="hasMarker">Whether the game still shows its own hand.</param>
    public static bool NeedsHand(bool hasMarker, bool inView) =>
        inView && !hasMarker;

    public static float Alpha(float age) => Share((Lifetime - age) / FadeTime);

    /// <summary>The size of a hint, which starts larger to catch the eye.</summary>
    public static float Pop(float age) => 1f + PopSize * (1f - Share(age / PopTime));

    /// <summary>Moves a hint below others that are already in its place.</summary>
    public static (float X, float Y) Free(
        (float X, float Y) wanted, List<(float X, float Y)> taken, float width, float height)
    {
        (float x, float y) = wanted;
        for (int i = 0; i < taken.Count; i++)
        {
            if (Math.Abs(taken[i].X - x) < width && Math.Abs(taken[i].Y - y) < height)
            {
                // A bit more than needed, or rounding could find the same overlap forever.
                y = taken[i].Y - height - 1f;
                // The new place may be taken by one that was fine before.
                i = -1;
            }
        }
        return (x, y);
    }

    private static float Share(float amount) => Math.Max(0f, Math.Min(1f, amount));

    private static double Degrees(double radians) => radians * 180.0 / Math.PI;
}
