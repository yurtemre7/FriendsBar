using System;

namespace FriendsBar.FriendBars;

/// <summary>How long a passed-out friend can still be helped, and what would help.</summary>
/// <param name="TimeLeft">In seconds.</param>
/// <param name="Carried">Stops the time, unless they are turning.</param>
/// <param name="Turning">Becomes a zombie at the end instead of dying.</param>
/// <param name="AtMost">They passed out before we were here, so less time may be left.</param>
/// <param name="MayWakeAlone">Enough of their effects can go away without help.</param>
public readonly record struct Rescue(
    float TimeLeft, bool Carried = false, bool Turning = false, bool AtMost = false, bool MayWakeAlone = false)
{
    private const float FullTime = 60f;
    private const float TimeWithoutHelp = 10f;
    private const int LastSeconds = 15;

    public int Seconds => (int)Math.Ceiling(TimeLeft);

    /// <summary>The time doesn't run out.</summary>
    public bool OnHold => Carried && !Turning;

    public bool Urgent => !OnHold && Seconds <= LastSeconds;

    public string Text
    {
        get
        {
            string time = AtMost ? $"under {Seconds} s" : $"{Seconds} s";
            return Turning ? $"zombie in {time}" : OnHold ? $"{time} (carried)" : time;
        }
    }

    /// <param name="deathTimer">The game's own timer. It rises from 0 to 1, and at 1 the friend dies.</param>
    /// <param name="nobodyLeftToHelp">The game hurries once everyone has passed out or died.</param>
    /// <param name="turning">About to become a zombie, which carrying doesn't stop.</param>
    public static Rescue From(
        float deathTimer, bool nobodyLeftToHelp, bool carried, bool turning,
        bool atMost = false, bool mayWakeAlone = false)
    {
        float left = Math.Max(0f, 1f - deathTimer) * (nobodyLeftToHelp ? TimeWithoutHelp : FullTime);
        return new Rescue(left, carried, turning, atMost, mayWakeAlone);
    }

    /// <summary>What wakes the friend. The game wakes them once their effects no longer fill the bar.</summary>
    /// <param name="statusSum">All their effects, where 1 is the whole bar.</param>
    public string Advice(float statusSum)
    {
        if (statusSum < 1f)
        {
            return "waking up";
        }

        // Exactly full isn't enough, so 20 over needs 21.
        int heal = (int)Math.Floor((statusSum - 1f) * 100f + 0.001f) + 1;
        return MayWakeAlone ? $"heal {heal}, may wake up alone" : $"heal {heal} to wake";
    }

    /// <summary>
    /// The place in the list: first who runs out of time soonest, then who is carried, then everyone else.
    /// </summary>
    public static float Rank(Rescue? rescue) => rescue switch
    {
        null => 2f * FullTime,
        { OnHold: true } => FullTime + 1f,
        { } running => running.TimeLeft,
    };
}
