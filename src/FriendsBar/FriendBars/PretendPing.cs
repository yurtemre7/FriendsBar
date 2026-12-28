using System;
using System.Linq;

namespace FriendsBar.FriendBars;

/// <summary>
/// Made-up pings for trying the hints alone. Like real ones they need a surface, so each has several
/// ways to look for one.
/// </summary>
public static class PretendPing
{
    /// <summary>Seconds from one ping to the next.</summary>
    public const float Period = 9f;

    private const float Ahead = 0f;
    private const float Right = 90f;
    private const float Behind = 170f;
    private const float Left = -90f;

    // Degrees above the horizon.
    private static readonly float[] LevelThenLower = [0f, -10f, -20f, -35f, -50f];

    /// <summary>Different for each ping.</summary>
    public static int NumberAt(float time) => (int)(time / Period);

    /// <summary>
    /// Goes through right, behind, left and high above. There is often nothing but sky above, so that one
    /// may end up behind.
    /// </summary>
    /// <returns>Directions to try in order, seen from a player looking level.</returns>
    public static (float Right, float Up, float Forward)[] Ways(int number) => (number % 4) switch
    {
        0 => Lower(Right),
        1 => Lower(Behind),
        2 => Lower(Left),
        _ => [Way(Ahead, 75f), Way(Ahead, 60f), .. Lower(-Behind)],
    };

    private static (float Right, float Up, float Forward)[] Lower(float turn) =>
        LevelThenLower.Select(height => Way(turn, height)).ToArray();

    private static (float Right, float Up, float Forward) Way(float turn, float height)
    {
        double around = turn * Math.PI / 180.0;
        double above = height * Math.PI / 180.0;
        return (
            (float)(Math.Sin(around) * Math.Cos(above)),
            (float)Math.Sin(above),
            (float)(Math.Cos(around) * Math.Cos(above)));
    }
}
