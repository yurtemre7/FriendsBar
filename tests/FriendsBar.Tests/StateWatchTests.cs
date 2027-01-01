using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class StateWatchTests
{
    private readonly StateWatch<int> watch = new();

    private static FriendValues Friend(
        string name, FriendState state, float full = 0f, string? carriedBy = null, bool turning = false) =>
        new(name, state, 0f, 0f, 0f, 0f, [full],
            Rescue: state == FriendState.PassedOut ? new Rescue(30f, carriedBy != null, turning) : null,
            CarriedBy: carriedBy);

    private List<string> See(params (int Friend, FriendState State)[] friends) =>
        watch.Update(0f, friends.Select(f => (f.Friend, Friend($"Friend {f.Friend}", f.State), (Whereabouts?)null)))
            .Select(news => news.Text).ToList();

    private List<News> SeeMika(FriendValues values, float now = 0f, Whereabouts? place = null) =>
        watch.Update(now, [(1, values, place)]);

    [Fact]
    public void Tells_once_when_a_friend_passes_out()
    {
        See((1, FriendState.Fine), (2, FriendState.Fine));
        Assert.Equal(["Friend 2 passed out"], See((1, FriendState.Fine), (2, FriendState.PassedOut)));
        Assert.Empty(See((1, FriendState.Fine), (2, FriendState.PassedOut)));
    }

    [Theory]
    [InlineData(FriendState.Fine)]
    [InlineData(FriendState.PassedOut)]
    public void Tells_when_a_friend_dies(FriendState before)
    {
        See((1, before));
        Assert.Equal(["Friend 1 died"], See((1, FriendState.Dead)));
    }

    [Fact]
    public void Says_nothing_about_how_a_friend_already_was()
    {
        Assert.Empty(See((1, FriendState.PassedOut), (2, FriendState.Dead)));
        Assert.Empty(watch.Update(0f, [(3, Friend("Mika", FriendState.PassedOut, carriedBy: "Ben"), null)]));
    }

    [Fact]
    public void Tells_when_a_friend_is_awake_again_and_when_they_pass_out_the_next_time()
    {
        See((1, FriendState.PassedOut));
        Assert.Equal(["Friend 1 is awake again"], See((1, FriendState.Fine)));
        Assert.Equal(["Friend 1 passed out"], See((1, FriendState.PassedOut)));
    }

    [Fact]
    public void Says_nothing_when_a_dead_friend_comes_back()
    {
        See((1, FriendState.Dead));
        Assert.Empty(See((1, FriendState.Fine)));
    }

    [Fact]
    public void Forgets_a_friend_who_was_away()
    {
        See((1, FriendState.Fine));
        See();
        Assert.Empty(See((1, FriendState.Dead)));
    }

    [Fact]
    public void Leaves_out_signs_that_could_make_a_name_act_as_formatting()
    {
        SeeMika(Friend("<size=900>Mika", FriendState.PassedOut));
        Assert.Equal(
            "size=900Ben is carrying size=900Mika",
            Assert.Single(SeeMika(Friend("<size=900>Mika", FriendState.PassedOut, carriedBy: "<size=900>Ben"))).Text);
        Assert.Equal("size=900Mika died", Assert.Single(SeeMika(Friend("<size=900>Mika", FriendState.Dead))).Text);
    }

    [Fact]
    public void Says_where_a_friend_passed_out()
    {
        SeeMika(Friend("Mika", FriendState.Fine));
        News news = Assert.Single(SeeMika(
            Friend("Mika", FriendState.PassedOut), place: new Whereabouts(Pointing.Down, 0f, 41, -40)));
        Assert.Equal(new News("Mika passed out, 40 m below you", Good: false), news);
    }

    [Fact]
    public void Tells_once_who_carries_a_friend_even_when_they_put_them_down_to_rest()
    {
        FriendValues lying = Friend("Mika", FriendState.PassedOut);
        FriendValues carried = Friend("Mika", FriendState.PassedOut, carriedBy: "Ben");
        SeeMika(lying);
        Assert.Equal([new News("Ben is carrying Mika", Good: true)], SeeMika(carried));
        Assert.Empty(SeeMika(lying));
        Assert.Empty(SeeMika(carried));
        Assert.Equal("Ida is carrying Mika", Assert.Single(SeeMika(carried with { CarriedBy = "Ida" })).Text);
    }

    [Fact]
    public void Tells_about_the_same_carrier_again_after_the_friend_was_awake()
    {
        FriendValues carried = Friend("Mika", FriendState.PassedOut, carriedBy: "Ben");
        SeeMika(carried);
        SeeMika(Friend("Mika", FriendState.Fine));
        SeeMika(Friend("Mika", FriendState.PassedOut));
        Assert.Single(SeeMika(carried));
    }

    [Fact]
    public void A_friend_with_many_spores_turns_into_a_zombie_instead_of_dying()
    {
        SeeMika(Friend("Mika", FriendState.PassedOut, turning: true));
        Assert.Equal("Mika turned into a zombie", Assert.Single(SeeMika(Friend("Mika", FriendState.Dead))).Text);
    }

    [Fact]
    public void Warns_once_when_a_bar_stays_full()
    {
        SeeMika(Friend("Mika", FriendState.Fine, full: 0.5f), now: 0f);
        Assert.Empty(SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 1f));
        Assert.Empty(SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 1.9f));
        Assert.Equal(
            [new News("Mika is about to pass out", Good: false)],
            SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 2f));
        // Going up and down around full isn't news each time.
        Assert.Empty(SeeMika(Friend("Mika", FriendState.Fine, full: 0.95f), now: 3f));
        Assert.Empty(SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 4f));
        Assert.Empty(SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 6f));
        SeeMika(Friend("Mika", FriendState.Fine, full: 0.5f), now: 7f);
        SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 8f);
        Assert.Single(SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 9f));
    }

    [Fact]
    public void Does_not_warn_about_a_short_peak_or_someone_who_cannot_pass_out()
    {
        SeeMika(Friend("Mika", FriendState.Fine), now: 0f);
        SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 1f);
        SeeMika(Friend("Mika", FriendState.Fine, full: 0.5f), now: 1.5f);
        Assert.Empty(SeeMika(Friend("Mika", FriendState.Fine, full: 1f), now: 2.4f));

        FriendValues skeleton = Friend("Mika", FriendState.Fine, full: 1f) with { CanPassOut = false };
        Assert.Empty(SeeMika(skeleton, now: 3f));
        Assert.Empty(SeeMika(skeleton, now: 9f));
    }
}
