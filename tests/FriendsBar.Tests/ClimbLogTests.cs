using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class ClimbLogTests
{
    private readonly ClimbLog<int> log = new();
    private float time;

    private static ScoutMoment Now(
        FriendState state = FriendState.Fine, float height = 0f, float speed = 0f, bool canFall = true,
        bool carrying = false) => new("Mika", state, height, speed, canFall, carrying);

    private List<(int Scout, string Name, int Metres)> See(params (int, ScoutMoment)[] scouts)
    {
        time += 0.1f;
        return log.Update(time, scouts);
    }

    private List<(int Scout, string Name, int Metres)> Fall(int scout, float metres, string name = "Mika")
    {
        List<(int, string, int)> told = [];
        for (int step = 0; step <= 30; step++)
        {
            bool falling = step is > 0 and <= 10;
            float height = 500f - metres * Math.Clamp(step, 0, 10) / 10f;
            told.AddRange(See((scout, Now(height: height, speed: falling ? metres : 0f) with { Name = name })));
        }
        return told;
    }

    private void PassOut(int scout, int times = 1)
    {
        for (int i = 0; i < times; i++)
        {
            See((scout, Now()));
            See((scout, Now(FriendState.PassedOut)));
            See((scout, Now(FriendState.PassedOut)));
        }
        See((scout, Now()));
    }

    private void Die(int scout, int times = 1)
    {
        for (int i = 0; i < times; i++)
        {
            See((scout, Now()));
            See((scout, Now(FriendState.Dead)));
        }
    }

    private void Carry(int scout, float seconds)
    {
        for (int i = 0; i <= Math.Round(seconds * 10f); i++)
        {
            See((scout, Now(carrying: true)));
        }
        See((scout, Now()));
    }

    [Fact]
    public void Tells_a_big_fall_once() => Assert.Equal([(1, "Mika", 43)], Fall(1, 43f));

    [Fact]
    public void Keeps_quiet_about_small_falls() => Assert.Empty(Fall(1, 14f));

    [Fact]
    public void Tells_the_fall_that_killed_someone()
    {
        See((1, Now(height: 100f)));
        See((1, Now(height: 80f, speed: 40f)));
        See((1, Now(height: 60f, speed: 40f)));
        Assert.Equal([(1, "Mika", 40)], See((1, Now(FriendState.Dead, height: 900f))));
    }

    [Fact]
    public void Leaves_out_coming_down_with_something_else()
    {
        for (int i = 0; i < 20; i++)
        {
            Assert.Empty(See((1, Now(height: 500f - 10f * i, speed: 100f, canFall: false))));
        }
        Assert.Empty(See((1, Now(height: 300f))));
    }

    [Fact]
    public void Gives_everyone_one_award()
    {
        Fall(1, 43f);
        Fall(2, 30f);
        PassOut(2, times: 5);
        PassOut(3, times: 2);
        Die(3, times: 3);
        Carry(4, seconds: 130f);
        Assert.Equal(
            ["Biggest fall: 43 m", "Passed out most: 5 times", "Died most: 3 times",
                "Carried friends longest: 2 min", "Never passed out"],
            log.Awards([1, 2, 3, 4, 5]));
    }

    [Fact]
    public void Keeps_the_biggest_of_several_falls()
    {
        Fall(1, 43f);
        Fall(1, 20f);
        Assert.Equal(["Biggest fall: 43 m"], log.Awards([1]));
    }

    [Fact]
    public void Gives_no_most_to_a_tie_or_to_someone_alone()
    {
        PassOut(1);
        PassOut(2);
        Assert.Equal(["Passed out once", "Passed out once"], log.Awards([1, 2]));
        PassOut(1);
        Assert.Equal(["Passed out 2 times"], log.Awards([1]));
    }

    [Fact]
    public void Says_once_for_a_single_time()
    {
        PassOut(1);
        Assert.Equal(["Passed out most: once", "Never passed out"], log.Awards([1, 2]));
    }

    [Theory]
    [InlineData(9f, "Never passed out")]
    [InlineData(45f, "Carried friends longest: 45 s")]
    [InlineData(61f, "Carried friends longest: 1 min")]
    public void Counts_carrying_only_when_it_was_more_than_a_moment(float seconds, string award)
    {
        Carry(1, seconds);
        Assert.Equal([award, "Never passed out"], log.Awards([1, 2]));
    }

    [Fact]
    public void Someone_who_died_without_passing_out_is_not_praised_for_it()
    {
        Die(1);
        Die(2);
        Assert.Equal(["Died once", "Died once"], log.Awards([1, 2]));
    }

    [Fact]
    public void Compares_only_the_scouts_it_is_asked_about()
    {
        Fall(1, 43f);
        Fall(2, 30f);
        Assert.Equal(["Biggest fall: 30 m", "Never passed out"], log.Awards([2, 3]));
    }

    [Fact]
    public void Doesnt_count_how_someone_already_was()
    {
        See((1, Now(FriendState.Dead)));
        Assert.Equal(["Never passed out"], log.Awards([1]));
    }

    [Fact]
    public void Starts_over_for_the_next_climb()
    {
        Fall(1, 43f);
        PassOut(1);
        log.Clear();
        Assert.Equal(["Never passed out"], log.Awards([1]));
    }
}
