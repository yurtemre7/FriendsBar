using System;

namespace FriendsBar.FriendBars;

/// <summary>
/// Made-up values for trying the bars alone. They exist only on this screen and are never sent to anyone.
/// In the first part of each loop a friend needs help, and in the second part you do.
/// </summary>
public static class PretendFriend
{
    public const int Count = 2;

    /// <summary>When you pass out, in seconds from the start of a loop.</summary>
    public const float YourTurn = 80f;

    public const float Loop = 121f;

    private const int ClimberIndex = 0;
    internal const string ClimberName = "Pretend climber";
    private const string CasualtyName = "Pretend casualty";

    // Positions in the game's CharacterAfflictions.STATUSTYPE.
    private const int Injury = 0;
    private const int Hunger = 1;
    private const int Cold = 2;
    private const int Drowsy = 6;
    private const int Weight = 7;
    private const int Spores = 10;

    // The casualty's part. They pass out three times, and each time something else helps.
    private const float PassesOut = 11f;
    private const float PickedUp = 18f;
    private const float PutDown = 24f;
    private const float Rescued = 28f;
    private const float FallsAsleep = 40f;
    private const float WakesAlone = 46f;
    private const float Turns = 57f;
    private const float Dies = 75f;

    // Your part.
    private const float ClimberComes = YourTurn + 6f;
    private const float ClimberArrives = YourTurn + 17f;
    private const float PickedUpYou = YourTurn + 20f;
    private const float PutYouDown = YourTurn + 27f;
    private const float ClimberLeaves = YourTurn + 29f;
    private const float EveryoneOut = YourTurn + 36f;

    public static FriendValues At(int index, float time, int statusCount)
    {
        float now = time % Loop;
        return now < YourTurn
            ? index == ClimberIndex ? Climber(now, statusCount) : Casualty(now, statusCount)
            : Helper(index, now, statusCount);
    }

    public static PretendPlace Place(int index, float time)
    {
        float now = time % Loop;
        if (now >= YourTurn)
        {
            PretendPose helping = now >= EveryoneOut ? PretendPose.Lying
                : index == ClimberIndex && now is >= ClimberComes and < ClimberArrives ? PretendPose.Walking
                : PretendPose.Standing;
            return index == ClimberIndex
                ? new PretendPlace(HelperDistance(now), 0f, 0f, helping)
                : new PretendPlace(26f, 12f, 0f, helping);
        }

        bool carrying = now is >= PickedUp and < PutDown;
        if (index == ClimberIndex)
        {
            float height = ClimbedHeight(now);
            return new PretendPlace(
                5f, -1.5f, height, height > 0f ? PretendPose.Climbing : PretendPose.Standing,
                height > 0f ? 0f : 180f);
        }
        if (carrying)
        {
            return new PretendPlace(5f, -1.5f, 0f, PretendPose.Carried);
        }
        bool awake = now is < PassesOut or (>= Rescued and < FallsAsleep) or (>= WakesAlone and < Turns);
        return new PretendPlace(9f, 2f, 0f, awake ? PretendPose.Standing : PretendPose.Lying);
    }

    /// <summary>Your own countdown, or null while you're awake.</summary>
    public static Rescue? YourRescue(float time)
    {
        float now = time % Loop;
        if (now < YourTurn)
        {
            return null;
        }

        bool carried = now is >= PickedUpYou and < PutYouDown;
        float used = Math.Min(now, EveryoneOut) - YourTurn
            - Math.Max(0f, Math.Min(now, PutYouDown) - PickedUpYou);
        float left = 60f - used;
        if (now >= EveryoneOut)
        {
            // As in the game, the rest of the time then runs six times as fast.
            left = Math.Max(0f, left / 6f - (now - EveryoneOut));
        }
        return new Rescue(left, carried);
    }

    /// <summary>The name of the pretend friend who carries you.</summary>
    public static string? YourCarrier(float time) =>
        YourRescue(time) is { Carried: true } ? ClimberName : null;

    /// <summary>Climbs up and down again once the casualty no longer needs carrying.</summary>
    private static float ClimbedHeight(float now) =>
        now < Rescued ? 0f : 12f * (1f - Math.Abs(1f - 2f * (now - Rescued) / (YourTurn - Rescued)));

    /// <summary>Stays away at first, comes to you, and leaves again after carrying you.</summary>
    private static float HelperDistance(float now) => now switch
    {
        < ClimberComes => 24f,
        < ClimberArrives => Between(24f, 2f, now, ClimberComes, ClimberArrives),
        < PickedUpYou => 2f,
        < PutYouDown => 1f,
        < ClimberLeaves => 2f,
        < EveryoneOut => Between(2f, 12f, now, ClimberLeaves, EveryoneOut),
        _ => 12f,
    };

    /// <summary>Keeps climbing and resting while getting hungrier, with extra stamina now and then.</summary>
    private static FriendValues Climber(float now, int statusCount)
    {
        var statuses = new float[statusCount];
        statuses[Weight] = 0.1f;
        statuses[Hunger] = 0.4f * Phase(now, 40f);
        float extra = Math.Max(0f, 0.5f - Phase(now, 20f));
        return Create(ClimberName, FriendState.Fine, statuses, Swing(now, 8f), extra);
    }

    private static FriendValues Casualty(float now, int statusCount)
    {
        var statuses = new float[statusCount];
        statuses[Cold] = 0.1f;
        switch (now)
        {
            // The bar is full for a few seconds before they pass out.
            case < PassesOut:
                statuses[Injury] = Math.Min(1.095f, Between(0.1f, 1f, now, 0f, 6f));
                return Conscious();
            case < PickedUp:
                statuses[Injury] = 1.095f;
                return PassedOut(60f - (now - PassesOut));
            case < PutDown:
                statuses[Injury] = 1.095f;
                return PassedOut(60f - (PickedUp - PassesOut), carried: true);
            // Someone has healed a part of it.
            case < Rescued:
                statuses[Injury] = 0.945f;
                return PassedOut(60f - (PickedUp - PassesOut) - (now - PutDown));
            case < FallsAsleep:
                statuses[Injury] = 0.4f;
                statuses[Drowsy] = Math.Min(0.545f, Between(0f, 0.5f, now, Rescued, 35f));
                return Conscious();
            case < WakesAlone:
                statuses[Injury] = 0.4f;
                statuses[Drowsy] = Between(0.545f, 0.5f, now, FallsAsleep, WakesAlone);
                return PassedOut(60f - (now - FallsAsleep), mayWakeAlone: true);
            case < Turns:
                statuses[Injury] = 0.4f;
                statuses[Spores] = Math.Min(0.6f, Between(0f, 0.5f, now, WakesAlone, 52f));
                return Conscious();
            case < Dies:
                statuses[Injury] = 0.4f;
                statuses[Spores] = 0.6f;
                return PassedOut(Dies - now, turning: true);
            default:
                statuses[Injury] = 0.4f;
                statuses[Spores] = 0.6f;
                return Create(CasualtyName, FriendState.Dead, statuses, staminaLeft: 0f, extra: 0f);
        }

        FriendValues Conscious() => Create(CasualtyName, FriendState.Fine, statuses, staminaLeft: 1f, extra: 0f);

        FriendValues PassedOut(
            float secondsLeft, bool carried = false, bool turning = false, bool mayWakeAlone = false) =>
            Create(CasualtyName, FriendState.PassedOut, statuses, staminaLeft: 0f, extra: 0f) with
            {
                Rescue = new Rescue(secondsLeft, carried, turning, MayWakeAlone: mayWakeAlone),
                CarriedBy = carried ? ClimberName : null,
            };
    }

    /// <summary>While you're the one who needs help. At the end they pass out too.</summary>
    private static FriendValues Helper(int index, float now, int statusCount)
    {
        string name = index == ClimberIndex ? ClimberName : CasualtyName;
        var statuses = new float[statusCount];
        statuses[Hunger] = 0.1f;
        statuses[Injury] = now < ClimberLeaves + 2f ? 0.2f : 1f;
        if (now < EveryoneOut)
        {
            return Create(name, FriendState.Fine, statuses, staminaLeft: 1f, extra: 0f);
        }

        return Create(name, FriendState.PassedOut, statuses, staminaLeft: 0f, extra: 0f) with
        {
            Rescue = new Rescue(10f - (now - EveryoneOut)),
        };
    }

    private static FriendValues Create(
        string name, FriendState state, float[] statuses, float staminaLeft, float extra)
    {
        float sum = 0f;
        foreach (float status in statuses)
        {
            sum += status;
        }
        float max = Math.Max(0f, 1f - sum);
        return new FriendValues(name, state, staminaLeft * max, max, extra, Petrify: 0f, statuses);
    }

    /// <summary>Goes evenly from one value to another, and on past it.</summary>
    private static float Between(float from, float to, float now, float start, float end) =>
        from + (to - from) * (now - start) / (end - start);

    /// <summary>Rises from 0 to 1, then starts again.</summary>
    private static float Phase(float time, float period) => time % period / period;

    /// <summary>Goes from 1 down to 0 and back.</summary>
    private static float Swing(float time, float period) => Math.Abs(1f - 2f * Phase(time, period));
}
