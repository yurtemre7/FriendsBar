using System;

namespace FriendsBar.FriendBars;

/// <summary>How long a passed-out friend can still be helped.</summary>
/// <param name="OnHold">The time doesn't run out while someone carries them.</param>
public readonly record struct Rescue(int Seconds, bool OnHold)
{
    private const float FullTime = 60f;
    private const float TimeWithoutHelp = 10f;

    public string Text => OnHold ? $"{Seconds} s (carried)" : $"{Seconds} s";

    /// <param name="deathTimer">The game's own timer. It rises from 0 to 1, and at 1 the friend dies.</param>
    /// <param name="nobodyLeftToHelp">The game hurries once everyone has passed out or died.</param>
    /// <param name="turning">About to become a zombie, which carrying doesn't stop.</param>
    public static Rescue From(float deathTimer, bool nobodyLeftToHelp, bool carried, bool turning)
    {
        float left = Math.Max(0f, 1f - deathTimer) * (nobodyLeftToHelp ? TimeWithoutHelp : FullTime);
        return new Rescue((int)Math.Ceiling(left), carried && !turning);
    }
}
