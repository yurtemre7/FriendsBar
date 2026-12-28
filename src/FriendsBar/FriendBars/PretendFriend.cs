using System;

namespace FriendsBar.FriendBars;

/// <summary>
/// Made-up values for trying the bars alone. They exist only on this screen and are never sent to anyone.
/// </summary>
public static class PretendFriend
{
    public const int Count = 2;

    // Positions in the game's CharacterAfflictions.STATUSTYPE.
    private const int Injury = 0;
    private const int Hunger = 1;
    private const int Cold = 2;
    private const int Weight = 7;

    public static FriendValues At(int index, float time, int statusCount) =>
        index == 0 ? Climber(time, statusCount) : Casualty(time, statusCount);

    /// <summary>How far above the ground a pretend friend is, in the engine's units. Only the climber climbs.</summary>
    public static float ClimbedHeight(int index, float time) =>
        index == 0 ? 12f * (1f - Swing(time, 30f)) : 0f;

    /// <summary>Keeps climbing and resting while getting hungrier, with extra stamina now and then.</summary>
    private static FriendValues Climber(float time, int statusCount)
    {
        var statuses = new float[statusCount];
        statuses[Weight] = 0.1f;
        statuses[Hunger] = 0.4f * Phase(time, 40f);
        float extra = Math.Max(0f, 0.5f - Phase(time, 20f));
        return Create("Pretend climber", FriendState.Fine, statuses, Swing(time, 8f), extra);
    }

    /// <summary>Gets hurt, passes out, is carried for a moment, dies and starts over.</summary>
    private static FriendValues Casualty(float time, int statusCount)
    {
        const float Loop = 30f;
        const float PutDown = 0.7f;
        const float Death = 0.8f;
        float progress = Phase(time, Loop);
        FriendState state = progress < 0.6f ? FriendState.Fine
            : progress < Death ? FriendState.PassedOut
            : FriendState.Dead;

        var statuses = new float[statusCount];
        statuses[Cold] = 0.1f;
        statuses[Injury] = Math.Min(0.9f, 0.1f + progress * 1.4f);
        FriendValues values =
            Create("Pretend casualty", state, statuses, state == FriendState.Fine ? 1f : 0f, 0f);
        if (state != FriendState.PassedOut)
        {
            return values;
        }

        float left = (Death - Math.Max(progress, PutDown)) * Loop;
        return values with { Rescue = new Rescue((int)Math.Ceiling(left), OnHold: progress < PutDown) };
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

    /// <summary>Rises from 0 to 1, then starts again.</summary>
    private static float Phase(float time, float period) => time % period / period;

    /// <summary>Goes from 1 down to 0 and back.</summary>
    private static float Swing(float time, float period) => Math.Abs(1f - 2f * Phase(time, period));
}
