using FriendshipPlus.FriendBars;
using Xunit;

namespace FriendshipPlus.Tests;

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
}
