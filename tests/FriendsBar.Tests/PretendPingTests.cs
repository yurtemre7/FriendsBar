using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class PretendPingTests
{
    [Fact]
    public void Tries_right_behind_left_and_above_first_in_turn()
    {
        Assert.True(PretendPing.Ways(0)[0].Right > 0.9f);
        Assert.True(PretendPing.Ways(1)[0].Forward < -0.9f);
        Assert.True(PretendPing.Ways(2)[0].Right < -0.9f);
        Assert.True(PretendPing.Ways(3)[0].Up > 0.9f);
        Assert.Equal(PretendPing.Ways(0), PretendPing.Ways(4));
    }

    [Fact]
    public void Looks_lower_when_there_is_no_surface_straight_ahead() =>
        Assert.All(Enumerable.Range(0, 4), number => Assert.Contains(PretendPing.Ways(number), way => way.Up < -0.5f));

    [Fact]
    public void Every_way_is_out_of_view_of_a_player_looking_ahead() =>
        Assert.All(
            Enumerable.Range(0, 4).SelectMany(PretendPing.Ways),
            way => Assert.True(way.Forward < 0.6f));

    [Fact]
    public void Leaves_a_pause_after_each_hint()
    {
        Assert.True(PretendPing.Period > PingRules.Lifetime + 1f);
        Assert.Equal(1, PretendPing.NumberAt(PretendPing.Period * 1.5f));
    }
}
