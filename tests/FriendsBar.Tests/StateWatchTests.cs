using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class StateWatchTests
{
    private readonly StateWatch<int> watch = new();

    private List<string> See(params (int Friend, FriendState State)[] friends) =>
        watch.Update(friends.Select(f => (f.Friend, $"Friend {f.Friend}", f.State)));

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
    }

    [Theory]
    [InlineData(FriendState.PassedOut)]
    [InlineData(FriendState.Dead)]
    public void Says_nothing_when_a_friend_recovers_but_tells_the_next_time(FriendState before)
    {
        See((1, before));
        Assert.Empty(See((1, FriendState.Fine)));
        Assert.Equal(["Friend 1 passed out"], See((1, FriendState.PassedOut)));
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
        watch.Update([(1, "<size=900>Mika", FriendState.Fine)]);
        Assert.Equal(["size=900Mika died"], watch.Update([(1, "<size=900>Mika", FriendState.Dead)]));
    }
}
