using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class RescueTests
{
    private static Rescue At(
        float deathTimer, bool nobodyLeftToHelp = false, bool carried = false, bool turning = false,
        bool atMost = false) =>
        Rescue.From(deathTimer, nobodyLeftToHelp, carried, turning, atMost);

    [Theory]
    [InlineData(0f, 60)]
    [InlineData(0.5f, 30)]
    [InlineData(0.99f, 1)]
    [InlineData(1.2f, 0)]
    public void Counts_down_a_minute(float deathTimer, int seconds) =>
        Assert.Equal(seconds, At(deathTimer).Seconds);

    [Fact]
    public void Counts_down_ten_seconds_when_nobody_is_left_to_help() =>
        Assert.Equal(5, At(0.5f, nobodyLeftToHelp: true).Seconds);

    [Theory]
    [InlineData(false, false, false, "30 s")]
    [InlineData(true, false, false, "30 s (carried)")]
    [InlineData(false, true, false, "zombie in 30 s")]
    [InlineData(true, true, false, "zombie in 30 s")]
    [InlineData(false, false, true, "under 30 s")]
    [InlineData(true, false, true, "under 30 s (carried)")]
    [InlineData(false, true, true, "zombie in under 30 s")]
    public void Says_what_the_time_means(bool carried, bool turning, bool atMost, string text) =>
        Assert.Equal(text, At(0.5f, carried: carried, turning: turning, atMost: atMost).Text);

    [Theory]
    [InlineData(15.1f, false, false, false)]
    [InlineData(15f, false, false, true)]
    [InlineData(5f, true, false, false)]
    [InlineData(5f, true, true, true)]
    public void The_last_seconds_are_urgent_unless_the_time_has_stopped(
        float left, bool carried, bool turning, bool urgent) =>
        Assert.Equal(urgent, new Rescue(left, carried, turning).Urgent);

    [Theory]
    [InlineData(1.195f, "heal 20 to wake")]
    [InlineData(1.2f, "heal 21 to wake")]
    [InlineData(1f, "heal 1 to wake")]
    [InlineData(0.99f, "waking up")]
    public void Says_how_much_to_heal_until_the_bar_is_no_longer_full(float statusSum, string advice) =>
        Assert.Equal(advice, new Rescue(30f).Advice(statusSum));

    [Fact]
    public void Says_when_a_friend_may_wake_up_without_help() =>
        Assert.Equal(
            "heal 5, may wake up alone", new Rescue(30f, MayWakeAlone: true).Advice(1.045f));

    [Fact]
    public void Lists_the_most_urgent_friend_first_and_keeps_the_order_of_the_rest()
    {
        Rescue?[] friends = [null, new Rescue(3f, Carried: true), new Rescue(40f), null, new Rescue(20f)];
        Assert.Equal(
            [4, 2, 1, 0, 3],
            Enumerable.Range(0, friends.Length).OrderBy(index => Rescue.Rank(friends[index])));
    }
}
