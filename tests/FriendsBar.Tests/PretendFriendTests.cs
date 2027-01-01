using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class PretendFriendTests
{
    private const int StatusCount = 15;

    private static IEnumerable<FriendValues> Loop(int index) =>
        Enumerable.Range(0, 1210).Select(step => PretendFriend.At(index, step * 0.1f, StatusCount));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Values_are_ones_the_game_could_have(int index)
    {
        foreach (FriendValues values in Loop(index))
        {
            Assert.Equal(StatusCount, values.Statuses.Length);
            // Effects can go beyond a full bar.
            Assert.InRange(values.StatusSum, 0f, 2f);
            Assert.Equal(Math.Max(0f, 1f - values.StatusSum), values.MaxStamina, 3);
            Assert.InRange(values.Stamina, 0f, values.MaxStamina + 0.001f);
            Assert.InRange(values.Extra, 0f, 1f);
        }
    }

    [Fact]
    public void First_friend_uses_up_and_regains_stamina_and_extra_stamina()
    {
        List<FriendValues> loop = Loop(0).Take(800).ToList();
        Assert.All(loop, values => Assert.Equal(FriendState.Fine, values.State));
        Assert.Contains(loop, values => values.Stamina < 0.05f);
        Assert.Contains(loop, values => values.Stamina > 0.6f);
        Assert.Contains(loop, values => values.Extra == 0f);
        Assert.Contains(loop, values => values.Extra > 0.3f);
    }

    [Fact]
    public void Second_friend_goes_through_every_state() =>
        Assert.Equal(
            [FriendState.Fine, FriendState.PassedOut, FriendState.Dead],
            Loop(1).Select(values => values.State).Distinct().Order());

    [Fact]
    public void Second_friend_has_a_countdown_only_while_passed_out() =>
        Assert.All(Loop(1), values => Assert.Equal(values.State == FriendState.PassedOut, values.Rescue != null));

    /// <summary>Everything the messages can say, in the order it happens.</summary>
    [Fact]
    public void Messages_follow_every_rescue()
    {
        var watch = new StateWatch<int>();
        List<string> messages = [];
        for (int step = 0; step < 1210; step++)
        {
            float time = step * 0.1f;
            messages.AddRange(watch.Update(time, Enumerable.Range(0, PretendFriend.Count)
                .Select(index => (index, PretendFriend.At(index, time, StatusCount), (Whereabouts?)null)))
                .Select(news => news.Text.Replace("Pretend ", "")));
        }
        Assert.Equal(
            [
                "casualty is about to pass out", "casualty passed out", "climber is carrying casualty",
                "casualty is awake again", "casualty is about to pass out", "casualty passed out",
                "casualty is awake again", "casualty is about to pass out", "casualty passed out",
                "casualty turned into a zombie",
                "climber is about to pass out", "casualty is about to pass out",
                "climber passed out", "casualty passed out",
            ],
            messages);
    }

    [Theory]
    [InlineData(11.05f, "60 s", "heal 20 to wake")]
    [InlineData(17.95f, "54 s", "heal 20 to wake")]
    [InlineData(18.05f, "53 s (carried)", "heal 20 to wake")]
    [InlineData(23.95f, "53 s (carried)", "heal 20 to wake")]
    [InlineData(27.95f, "50 s", "heal 5 to wake")]
    [InlineData(40.05f, "60 s", "heal 5, may wake up alone")]
    [InlineData(57.05f, "zombie in 18 s", "heal 11 to wake")]
    [InlineData(74.95f, "zombie in 1 s", "heal 11 to wake")]
    public void Second_friends_countdown_says_what_helps(float time, string text, string advice)
    {
        FriendValues values = PretendFriend.At(1, time, StatusCount);
        Assert.Equal(text, values.Rescue?.Text);
        Assert.Equal(advice, values.Rescue?.Advice(values.StatusSum));
    }

    [Theory]
    [InlineData(79.9f, null)]
    [InlineData(80.1f, "60 s")]
    [InlineData(99.9f, "41 s")]
    [InlineData(103f, "40 s (carried)")]
    [InlineData(115.9f, "32 s")]
    [InlineData(116.1f, "6 s")]
    [InlineData(120.9f, "1 s")]
    public void You_pass_out_in_the_second_part(float time, string? text) =>
        Assert.Equal(text, PretendFriend.YourRescue(time)?.Text);
}
