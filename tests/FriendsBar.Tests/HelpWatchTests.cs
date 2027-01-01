using System.Numerics;
using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class HelpWatchTests
{
    private const float Frame = 1f / 30f;

    private readonly HelpWatch<string> watch = new();
    private Vector3 you;
    private float now;

    private HelpLine? See(params (string Name, float Distance)[] friends) =>
        watch.Update(now, you, friends.Select(f => (f.Name, f.Name, true, new Vector3(f.Distance, 0f, 0f))));

    /// <summary>Each different line, without its distance, in the order it appears.</summary>
    private List<HelpKind> Play(float seconds, Func<float, (string, float)[]> friends)
    {
        List<HelpKind> kinds = [];
        for (float time = 0f; time <= seconds; time += Frame, now += Frame)
        {
            HelpKind kind = See(friends(time))!.Value.Kind;
            if (kinds.Count == 0 || kinds[^1] != kind)
            {
                kinds.Add(kind);
            }
        }
        return kinds;
    }

    private static float Path(float time, params (float Time, float Distance)[] points)
    {
        for (int i = 1; i < points.Length; i++)
        {
            if (time <= points[i].Time)
            {
                float share = (time - points[i - 1].Time) / (points[i].Time - points[i - 1].Time);
                return points[i - 1].Distance + share * (points[i].Distance - points[i - 1].Distance);
            }
        }
        return points[^1].Distance;
    }

    [Fact]
    public void Starts_with_who_is_nearest() =>
        Assert.Equal("Ben is nearest, 41 m", See(("Mia", 47f), ("Ben", 41.2f))!.Value.Text);

    /// <summary>The first example in the design: a few steps, then coming with a detour round a rock.</summary>
    [Fact]
    public void A_few_steps_change_nothing_and_a_detour_does_not_cancel_it() =>
        Assert.Equal(
            [HelpKind.Nearest, HelpKind.GettingCloser, HelpKind.Beside],
            Play(60f, time => [("Ben", Path(
                time, (0, 42), (6, 42), (10, 40.5f), (14, 41), (26, 24), (31, 27), (44, 9), (48, 3), (60, 2)))]));

    /// <summary>The second example in the design.</summary>
    [Fact]
    public void Goes_back_to_the_plain_fact_when_a_friend_only_passed_by() =>
        Assert.Equal(
            [HelpKind.Nearest, HelpKind.GettingCloser, HelpKind.Nearest],
            Play(60f, time => [("Ben", Path(
                time, (0, 45), (8, 44), (20, 25), (23, 24), (36, 36), (48, 45), (60, 46)))]));

    [Fact]
    public void Gives_up_when_a_friend_stops_halfway() =>
        Assert.Equal(
            [HelpKind.Nearest, HelpKind.GettingCloser, HelpKind.Nearest],
            Play(20f, time => [("Ben", Path(time, (0, 40), (8, 20), (20, 20)))]));

    [Fact]
    public void Small_steps_back_and_forth_are_not_getting_closer() =>
        Assert.Equal(
            [HelpKind.Nearest], Play(30f, time => [("Ben", 20f + MathF.Sin(time * 2f))]));

    [Fact]
    public void Slow_climbing_still_counts_as_getting_closer() =>
        Assert.Equal(
            [HelpKind.Nearest, HelpKind.GettingCloser], Play(30f, time => [("Ben", 40f - 0.8f * time)]));

    [Fact]
    public void Beside_you_does_not_flicker_at_its_edge() =>
        Assert.Equal(
            [HelpKind.Beside], Play(20f, time => [("Ben", 4f + MathF.Sin(time * 3f - MathF.PI / 2f))]));

    [Fact]
    public void Sliding_towards_a_friend_is_not_help_coming()
    {
        for (float time = 0f; time < 5f; time += Frame, now += Frame)
        {
            you = new Vector3(4f * time, 0f, 0f);
            Assert.Equal(HelpKind.Nearest, See(("Ben", 40f))!.Value.Kind);
        }
        Assert.Equal(20, See(("Ben", 40f))!.Value.Distance);
    }

    [Fact]
    public void Being_moved_by_the_game_is_not_getting_closer()
    {
        See(("Ben", 80f));
        now += Frame;
        Assert.Equal(HelpKind.Nearest, See(("Ben", 30f))!.Value.Kind);
    }

    [Fact]
    public void Names_the_friend_who_is_getting_closer_even_if_another_is_nearer()
    {
        Play(4f, time => [("Mia", 15f), ("Ben", 40f - 3f * time)]);
        Assert.Equal("Ben is getting closer, 28 m", See(("Mia", 15f), ("Ben", 28f))!.Value.Text);
    }

    [Fact]
    public void Changes_the_name_only_when_another_friend_is_clearly_nearer()
    {
        Assert.Equal("Ben", See(("Ben", 30f), ("Mia", 31f))!.Value.Name);
        now += Frame;
        Assert.Equal("Ben", See(("Ben", 30f), ("Mia", 28.5f))!.Value.Name);
        now += 10f;
        Assert.Equal("Mia", See(("Ben", 30f), ("Mia", 24.9f))!.Value.Name);
    }

    [Fact]
    public void Never_names_a_friend_who_cannot_help()
    {
        HelpLine? line = watch.Update(
            0f, default, [("Ben", "Ben", false, new Vector3(5f)), ("Mia", "Mia", true, new Vector3(30f, 0f, 0f))]);
        Assert.Equal("Mia", line!.Value.Name);

        line = watch.Update(0f, default, [("Ben", "Ben", false, default), ("Mia", "Mia", false, default)]);
        Assert.Equal("Nobody is awake to help", line!.Value.Text);
        Assert.False(line.Value.Hopeful);
    }

    [Fact]
    public void Says_nothing_when_you_are_alone() => Assert.Null(See());

    [Fact]
    public void Starts_over_the_next_time()
    {
        Play(4f, time => [("Ben", 40f - 3f * time)]);
        watch.Clear();
        Assert.Equal(HelpKind.Nearest, See(("Ben", 28f))!.Value.Kind);
    }

    [Theory]
    [InlineData(false, "Your time is paused")]
    [InlineData(true, "Your time is still running")]
    public void Says_whether_being_carried_stops_your_time(bool timeRuns, string detail)
    {
        var line = new HelpLine(HelpKind.Carrying, "Ben", TimeRuns: timeRuns);
        Assert.Equal("Ben is carrying you", line.Text);
        Assert.Equal(detail, line.Detail);
    }

    [Fact]
    public void Preview_goes_through_every_line_while_you_are_passed_out()
    {
        List<string> lines = [];
        for (float time = PretendFriend.YourTurn; time < PretendFriend.Loop; time += Frame)
        {
            HelpLine line = PretendFriend.YourCarrier(time) is { } carrier
                ? new HelpLine(HelpKind.Carrying, carrier)
                : watch.Update(time, default, Enumerable.Range(0, PretendFriend.Count).Select(index =>
                {
                    FriendValues values = PretendFriend.At(index, time, 15);
                    (float ahead, float right, float up) = PretendFriend.Place(index, time);
                    return (values.Name, values.Name, values.State == FriendState.Fine,
                        new Vector3(ahead, right, up) * 1.6f);
                }))!.Value;
            string text = $"{line.Kind} {line.Name}".Trim();
            if (lines.LastOrDefault() != text)
            {
                lines.Add(text);
            }
        }
        Assert.Equal(
            [
                "Nearest Pretend climber", "GettingCloser Pretend climber", "Beside Pretend climber",
                "Carrying Pretend climber", "Beside Pretend climber", "Nearest Pretend climber", "NobodyAwake",
            ],
            lines);
    }
}
