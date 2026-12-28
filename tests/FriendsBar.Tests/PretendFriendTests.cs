using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class PretendFriendTests
{
    private const int StatusCount = 15;

    private static IEnumerable<FriendValues> Loop(int index) =>
        Enumerable.Range(0, 1200).Select(step => PretendFriend.At(index, step * 0.1f, StatusCount));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Values_are_ones_the_game_could_have(int index)
    {
        foreach (FriendValues values in Loop(index))
        {
            Assert.Equal(StatusCount, values.Statuses.Length);
            Assert.InRange(values.StatusSum, 0f, 1.001f);
            Assert.Equal(Math.Max(0f, 1f - values.StatusSum), values.MaxStamina, 3);
            Assert.InRange(values.Stamina, 0f, values.MaxStamina + 0.001f);
            Assert.InRange(values.Extra, 0f, 1f);
        }
    }

    [Fact]
    public void First_friend_uses_up_and_regains_stamina_and_extra_stamina()
    {
        List<FriendValues> loop = Loop(0).ToList();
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

    /// <summary>Everything the bars and alerts can show, in the order it happens.</summary>
    [Fact]
    public void Second_friend_is_carried_and_rescued_before_dying_the_next_time()
    {
        List<string> scenes = [];
        foreach (FriendValues values in Loop(1).Take(540))
        {
            string scene = values.Rescue is { OnHold: true } ? "Carried" : values.State.ToString();
            if (scenes.LastOrDefault() != scene)
            {
                scenes.Add(scene);
            }
        }
        Assert.Equal(["Fine", "PassedOut", "Carried", "PassedOut", "Fine", "PassedOut", "Dead"], scenes);
    }

    [Theory]
    [InlineData(10.05f, "60 s")]
    [InlineData(17.95f, "53 s")]
    [InlineData(18.05f, "52 s (carried)")]
    [InlineData(23.95f, "52 s (carried)")]
    [InlineData(27.95f, "49 s")]
    [InlineData(36.05f, "10 s")]
    [InlineData(45.95f, "1 s")]
    public void Second_friends_countdown_runs_and_pauses(float time, string text) =>
        Assert.Equal(text, PretendFriend.At(1, time, StatusCount).Rescue?.Text);

    /// <summary>Sampled like the mod does it, so this is what the message and the award say.</summary>
    [Fact]
    public void First_friend_has_the_same_big_fall_every_half_minute()
    {
        var watch = new FallWatch();
        List<int> falls = [];
        for (float time = 0f; time < 90f; time += 0.02f)
        {
            if (watch.Update(
                time, PretendFriend.ClimbedHeight(0, time) * 1.6f, PretendFriend.FallSpeed(0, time) * 1.6f)
                is float metres)
            {
                falls.Add((int)Math.Round(metres));
            }
        }
        Assert.Equal([24, 24, 24], falls);
    }

    [Fact]
    public void Second_friend_stays_on_the_ground() =>
        Assert.All(Enumerable.Range(0, 600), step =>
        {
            Assert.Equal(0f, PretendFriend.ClimbedHeight(1, step * 0.1f));
            Assert.Equal(0f, PretendFriend.FallSpeed(1, step * 0.1f));
        });
}
