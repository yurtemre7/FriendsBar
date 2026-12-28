using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class RescueTests
{
    [Theory]
    [InlineData(0f, 60)]
    [InlineData(0.5f, 30)]
    [InlineData(0.99f, 1)]
    [InlineData(1.2f, 0)]
    public void Counts_down_a_minute(float deathTimer, int seconds) =>
        Assert.Equal(seconds, Rescue.From(deathTimer, nobodyLeftToHelp: false, carried: false, turning: false).Seconds);

    [Fact]
    public void Counts_down_ten_seconds_when_nobody_is_left_to_help() =>
        Assert.Equal(5, Rescue.From(0.5f, nobodyLeftToHelp: true, carried: false, turning: false).Seconds);

    [Fact]
    public void Is_on_hold_while_the_friend_is_carried() =>
        Assert.Equal("30 s (carried)", Rescue.From(0.5f, false, carried: true, turning: false).Text);

    [Fact]
    public void Carrying_does_not_stop_a_friend_from_turning_into_a_zombie() =>
        Assert.Equal("30 s", Rescue.From(0.5f, false, carried: true, turning: true).Text);
}
