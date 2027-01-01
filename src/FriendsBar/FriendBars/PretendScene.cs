using System;
using System.Linq;

namespace FriendsBar.FriendBars;

/// <summary>What Preview shows. The number is also the key on the number pad.</summary>
public enum PreviewScene
{
    /// <summary>The two-minute loop of <see cref="PretendFriend"/>.</summary>
    Tour,
    Climbing,
    NeedsHelp,
    Carried,
    LastSeconds,
    HelpIsComing,
    CarriesYou,
    Ping,
    BigFall,
}

public enum PretendPose
{
    Standing,
    Walking,
    Climbing,
    Lying,
    Carried,
    Falling,
}

/// <summary>
/// Where a pretend friend is, in the engine's units from you: ahead, to the right and above the ground.
/// </summary>
/// <param name="Turn">Which way they look, in degrees to the right. 0 is away from you.</param>
public readonly record struct PretendPlace(
    float Ahead, float Right, float Up, PretendPose Pose = PretendPose.Standing, float Turn = 180f);

/// <summary>
/// Single moments of a climb that stay as they are, for trying one thing or taking a picture of it. Each
/// starts a few seconds earlier, so the messages that belong to it appear too. Made up, like everything in
/// Preview, and never sent to anyone.
/// </summary>
public static class PretendScene
{
    public const int Friends = 3;
    public const int Count = 9;

    /// <summary>When something happens, in seconds after the start. Then the scene stays as it is.</summary>
    public const float Happens = 2f;

    /// <summary>Seconds from one ping to the next, a little longer than their arrows last.</summary>
    public const float PingEvery = 8f;

    public const int FallMetres = 43;

    private const int Mika = 0;
    private const int Ben = 1;
    private const int Noa = 2;

    // The faller is this far up at the start. The engine's units are 1.6 metres.
    private const float FallHeight = FallMetres / 1.6f;
    private const float FallTime = 1.4f;

    // Positions in the game's CharacterAfflictions.STATUSTYPE.
    private const int Injury = 0;
    private const int Hunger = 1;
    private const int Cold = 2;
    private const int Drowsy = 6;
    private const int Weight = 7;
    private const int Hot = 8;
    private const int Spores = 10;

    private static readonly string[] Names = ["Mika", "Ben", "Noa"];

    public static string Name(int index) => Names[index];

    public static PreviewScene Next(PreviewScene scene) => (PreviewScene)(((int)scene + 1) % Count);

    public static string Title(PreviewScene scene) => scene switch
    {
        PreviewScene.Tour => "the whole tour",
        PreviewScene.Climbing => "climbing together",
        PreviewScene.NeedsHelp => "a friend needs help",
        PreviewScene.Carried => "a friend is carried",
        PreviewScene.LastSeconds => "the last seconds",
        PreviewScene.HelpIsComing => "help is coming for you",
        PreviewScene.CarriesYou => "a friend carries you",
        PreviewScene.Ping => "pings out of view",
        _ => "a big fall",
    };

    /// <summary>Not for the tour, which has its own friends.</summary>
    /// <param name="age">In seconds since the scene started.</param>
    public static FriendValues Values(PreviewScene scene, int index, float age, int statusCount)
    {
        bool after = age >= Happens;
        return (scene, index) switch
        {
            (PreviewScene.NeedsHelp, Mika) => after
                ? Out(43f, (Injury, 0.95f), (Cold, 0.145f), (Hunger, 0.1f))
                : Awake(1f, 0f, (Injury, age < 0.5f ? 0.6f : 0.95f), (Cold, 0.145f), (Hunger, 0.1f)),
            (PreviewScene.NeedsHelp, Ben) => Awake(0.8f, 0.2f, (Injury, 0.1f), (Weight, 0.15f)),
            (PreviewScene.NeedsHelp, Noa) => Awake(0.45f, 0f, (Hunger, 0.2f), (Cold, 0.1f)),

            (PreviewScene.Carried, Mika) => Out(
                31f, (Injury, 0.95f), (Cold, 0.145f)) with
            {
                Rescue = new Rescue(31f, Carried: after),
                CarriedBy = after ? Names[Ben] : null,
            },
            (PreviewScene.Carried, Ben) => Awake(0.6f, 0f, (Injury, 0.1f), (Weight, 0.25f)),

            (PreviewScene.LastSeconds, Mika) => Out(9f, (Injury, 0.75f), (Hunger, 0.3f)),
            (PreviewScene.LastSeconds, Noa) => Out(24f, (Injury, 0.45f), (Spores, 0.6f)) with
            {
                Rescue = new Rescue(24f, Turning: true),
            },

            (PreviewScene.BigFall, Noa) => after
                ? Awake(1f, 0f, (Injury, 0.55f), (Hunger, 0.1f))
                : Awake(0f, 0f, (Hunger, 0.1f)),

            (_, Mika) => Awake(0.5f, 0f, (Injury, 0.1f), (Hunger, 0.15f), (Weight, 0.1f)),
            (_, Ben) => Awake(0.9f, 0.3f, (Cold, 0.1f), (Weight, 0.15f)),
            _ => Awake(0.15f, 0f, (Hunger, 0.25f), (Hot, 0.1f), (Drowsy, 0.1f)),
        };

        FriendValues Awake(float staminaLeft, float extra, params (int Status, float Amount)[] effects) =>
            Create(FriendState.Fine, staminaLeft, extra, effects);

        FriendValues Out(float secondsLeft, params (int Status, float Amount)[] effects) =>
            Create(FriendState.PassedOut, 0f, 0f, effects) with { Rescue = new Rescue(secondsLeft) };

        FriendValues Create(
            FriendState state, float staminaLeft, float extra, (int Status, float Amount)[] effects)
        {
            var statuses = new float[statusCount];
            foreach ((int status, float amount) in effects)
            {
                statuses[status] = amount;
            }
            float max = Math.Max(0f, 1f - statuses.Sum());
            return new FriendValues(
                Names[index], state, staminaLeft * max, max, extra, Petrify: 0f, statuses);
        }
    }

    /// <summary>Not for the tour, which has its own friends.</summary>
    public static PretendPlace Place(PreviewScene scene, int index, float age) => (scene, index) switch
    {
        (PreviewScene.NeedsHelp, Mika) => age < Happens
            ? new PretendPlace(4.2f, 0.4f, 0f)
            : new PretendPlace(4.2f, 0.4f, 0f, PretendPose.Lying, 100f),
        (PreviewScene.NeedsHelp, Ben) => new PretendPlace(5.2f, 2.2f, 0f, Turn: -110f),

        (PreviewScene.Carried, Mika) => age < Happens
            ? new PretendPlace(5f, 0.5f, 0f, PretendPose.Lying, 100f)
            : new PretendPlace(4.2f, 0.8f, 0f, PretendPose.Carried, -140f),
        (PreviewScene.Carried, Ben) => new PretendPlace(4.2f, 0.8f, 0f, PretendPose.Standing, -140f),

        (PreviewScene.LastSeconds, Mika) => new PretendPlace(4f, -0.8f, 0f, PretendPose.Lying, 100f),
        (PreviewScene.LastSeconds, Noa) => new PretendPlace(5.5f, 2f, 0f, PretendPose.Lying, -60f),
        (PreviewScene.LastSeconds, Ben) => new PretendPlace(18f, 6f, 0f),

        (PreviewScene.HelpIsComing, Ben) => new PretendPlace(
            HelperDistance(age), 0.6f, 0f, PretendPose.Walking),
        (PreviewScene.CarriesYou, Ben) => new PretendPlace(1f, 0.2f, 0f, PretendPose.Standing, 0f),

        (PreviewScene.BigFall, Noa) => age < Happens
            ? new PretendPlace(
                7f, 1.5f, FallHeight * (1f - Square(Math.Max(0f, age - Happens + FallTime) / FallTime)),
                PretendPose.Falling)
            : new PretendPlace(7f, 1.5f, 0f, PretendPose.Lying, 60f),

        (_, Mika) => new PretendPlace(6f, -2.2f, 3.2f, PretendPose.Climbing, 0f),
        (_, Ben) => new PretendPlace(4.5f, 1.8f, 0f, Turn: -150f),
        _ => new PretendPlace(20f, 7f, 9f, PretendPose.Climbing, 0f),
    };

    /// <summary>Your own countdown, or null while you're awake.</summary>
    public static Rescue? YourRescue(PreviewScene scene) => scene switch
    {
        PreviewScene.HelpIsComing => new Rescue(38f),
        PreviewScene.CarriesYou => new Rescue(21f, Carried: true),
        _ => null,
    };

    /// <summary>The name of the pretend friend who carries you.</summary>
    public static string? YourCarrier(PreviewScene scene) =>
        scene == PreviewScene.CarriesYou ? Names[Ben] : null;

    /// <summary>
    /// Runs up quickly, then goes on slowly enough to stay "getting closer" for two minutes.
    /// </summary>
    private static float HelperDistance(float age) => age < 4f
        ? 24f - 3f * age
        : Math.Max(3f, 12f - 0.08f * (age - 4f));

    private static float Square(float value) => value * value;
}
