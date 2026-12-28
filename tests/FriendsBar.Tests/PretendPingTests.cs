using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class PretendPingTests
{
    [Fact]
    public void Pings_right_behind_left_and_above_in_turn()
    {
        List<PretendPing> pings =
            Enumerable.Range(0, 400).Select(step => PretendPing.At(step * 0.1f)).Distinct().ToList();
        Assert.Equal([0, 1, 2, 3, 4], pings.Select(ping => ping.Number));
        Assert.True(pings[0].Right > 0f);
        Assert.True(pings[1].Forward < 0f);
        Assert.True(pings[2].Right < 0f);
        Assert.True(pings[3].Up > 0f);
        Assert.Equal(pings[0] with { Number = 4 }, pings[4]);
    }

    [Fact]
    public void Leaves_a_pause_after_each_hint() =>
        Assert.True(PretendPing.Period > PingRules.Lifetime + 1f);
}
