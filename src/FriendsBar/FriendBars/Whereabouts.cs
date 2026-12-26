using System;

namespace FriendsBar.FriendBars;

public enum Pointing
{
    /// <summary>Towards the friend, seen from above.</summary>
    Around,
    Up,
    Down,
}

/// <summary>Where a friend is, seen from the player. Needs neither Unity nor the game.</summary>
/// <param name="Angle">Clockwise in degrees from straight ahead.</param>
/// <param name="Distance">In the game's metres, in a straight line.</param>
/// <param name="Height">In the game's metres. Negative means below.</param>
public readonly record struct Whereabouts(Pointing Pointing, float Angle, int Distance, int Height)
{
    // Smaller differences are only uneven ground.
    private const int MinHeight = 5;

    // About 14 degrees from vertical. Closer than that, small steps would swing the arrow around.
    private const float SteepShare = 0.25f;

    public bool ShowsHeight => Math.Abs(Height) >= MinHeight;

    /// <summary>
    /// Takes the way to the friend in the engine's units. Right and forward are level and follow the camera.
    /// </summary>
    public static Whereabouts From(float right, float up, float forward, float metresPerUnit)
    {
        double level = Math.Sqrt(right * right + forward * forward);
        double distance = Math.Sqrt(level * level + up * up);
        int height = Round(up * metresPerUnit);

        bool steep = Math.Abs(height) >= MinHeight && level < Math.Abs(up) * SteepShare;
        Pointing pointing = !steep ? Pointing.Around : up > 0f ? Pointing.Up : Pointing.Down;
        float angle = (float)(Math.Atan2(right, forward) * 180.0 / Math.PI);
        return new Whereabouts(pointing, angle, Round(distance * metresPerUnit), height);
    }

    private static int Round(double metres) => (int)Math.Round(metres, MidpointRounding.AwayFromZero);
}
