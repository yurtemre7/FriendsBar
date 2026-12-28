namespace FriendsBar.FriendBars;

/// <summary>A made-up ping for trying the hints alone, seen from the player when it appears.</summary>
/// <param name="Number">Different for each ping.</param>
public readonly record struct PretendPing(int Number, float Right, float Up, float Forward)
{
    /// <summary>Seconds from one ping to the next.</summary>
    public const float Period = 9f;

    /// <summary>To the right, behind, to the left and high above, then from the start.</summary>
    public static PretendPing At(float time)
    {
        int number = (int)(time / Period);
        return (number % 4) switch
        {
            0 => new PretendPing(number, Right: 15f, Up: 0f, Forward: 0f),
            1 => new PretendPing(number, Right: 2f, Up: 0f, Forward: -15f),
            2 => new PretendPing(number, Right: -15f, Up: 0f, Forward: 0f),
            _ => new PretendPing(number, Right: 0f, Up: 20f, Forward: 6f),
        };
    }
}
