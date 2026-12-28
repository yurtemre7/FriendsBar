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

    private const float ClimbPeriod = 30f;
    private const float LosesGrip = 24f;
    private const float ClimbTop = 15f;
    private const float Gravity = 20f;

    public static FriendValues At(int index, float time, int statusCount) =>
        index == 0 ? Climber(time, statusCount) : Casualty(time, statusCount);

    /// <summary>
    /// How far above the ground a pretend friend is, in the engine's units. The climber climbs, falls all
    /// the way down and rests. The casualty stays on the ground.
    /// </summary>
    public static float ClimbedHeight(int index, float time)
    {
        float now = time % ClimbPeriod;
        return index != 0 ? 0f
            : now < LosesGrip ? ClimbTop * now / LosesGrip
            : Math.Max(0f, ClimbTop - Gravity / 2f * (now - LosesGrip) * (now - LosesGrip));
    }

    /// <summary>How quickly a pretend friend is falling, in the engine's units per second.</summary>
    public static float FallSpeed(int index, float time) =>
        index == 0 && time % ClimbPeriod >= LosesGrip && ClimbedHeight(index, time) > 0f
            ? Gravity * (time % ClimbPeriod - LosesGrip)
            : 0f;

    /// <summary>Keeps climbing and resting while getting hungrier, with extra stamina now and then.</summary>
    private static FriendValues Climber(float time, int statusCount)
    {
        var statuses = new float[statusCount];
        statuses[Weight] = 0.1f;
        statuses[Hunger] = 0.4f * Phase(time, 40f);
        float extra = Math.Max(0f, 0.5f - Phase(time, 20f));
        return Create("Pretend climber", FriendState.Fine, statuses, Swing(time, 8f), extra);
    }

    /// <summary>
    /// Passes out, is carried, put down and rescued. Then passes out again with little time left, dies
    /// and starts over.
    /// </summary>
    private static FriendValues Casualty(float time, int statusCount)
    {
        const float PassesOut = 10f;
        const float PickedUp = 18f;
        const float PutDown = 24f;
        const float Rescued = 28f;
        const float PassesOutAgain = 36f;
        const float Dies = 46f;
        const float StartsOver = 54f;

        float now = time % StartsOver;
        return now switch
        {
            < PassesOut => Conscious(injury: Between(0.1f, 0.9f, now / PassesOut)),
            < PickedUp => PassedOut(60f - (now - PassesOut), carried: false),
            < PutDown => PassedOut(60f - (PickedUp - PassesOut), carried: true),
            < Rescued => PassedOut(60f - (PickedUp - PassesOut) - (now - PutDown), carried: false),
            < PassesOutAgain => Conscious(
                injury: Between(0.4f, 0.9f, (now - Rescued) / (PassesOutAgain - Rescued))),
            < Dies => PassedOut(Dies - now, carried: false),
            _ => Show(FriendState.Dead, injury: 0.9f, rescue: null),
        };

        FriendValues Conscious(float injury) => Show(FriendState.Fine, injury, rescue: null);

        FriendValues PassedOut(float secondsLeft, bool carried) => Show(
            FriendState.PassedOut, injury: 0.9f, new Rescue((int)Math.Ceiling(secondsLeft), carried));

        FriendValues Show(FriendState state, float injury, Rescue? rescue)
        {
            var statuses = new float[statusCount];
            statuses[Cold] = 0.1f;
            statuses[Injury] = injury;
            float staminaLeft = state == FriendState.Fine ? 1f : 0f;
            return Create("Pretend casualty", state, statuses, staminaLeft, extra: 0f) with { Rescue = rescue };
        }
    }

    private static float Between(float from, float to, float share) => from + (to - from) * share;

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
