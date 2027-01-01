using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class WhereaboutsTests
{
    [Theory]
    [InlineData(0f, 10f, 0f)] // ahead
    [InlineData(10f, 0f, 90f)] // to the right
    [InlineData(0f, -10f, 180f)] // behind
    [InlineData(-10f, 0f, -90f)] // to the left
    [InlineData(10f, 10f, 45f)]
    public void Arrow_turns_clockwise_from_straight_ahead(float right, float forward, float angle)
    {
        Whereabouts friend = Whereabouts.From(right, 0f, forward, 1f);
        Assert.Equal(Pointing.Around, friend.Pointing);
        Assert.Equal(angle, friend.Angle, 3);
    }

    [Fact]
    public void Distance_and_height_are_in_the_games_metres()
    {
        Whereabouts friend = Whereabouts.From(0f, 30f, 40f, 1.6f);
        Assert.Equal(80, friend.Distance);
        Assert.Equal(48, friend.Height);
        Assert.True(friend.ShowsHeight);
    }

    [Theory]
    [InlineData(4f, false)]
    [InlineData(5f, true)]
    [InlineData(-4f, false)]
    [InlineData(-5f, true)]
    public void Small_height_differences_are_left_out(float up, bool shown) =>
        Assert.Equal(shown, Whereabouts.From(0f, up, 50f, 1f).ShowsHeight);

    [Theory]
    [InlineData(40f, 2f, Pointing.Up)]
    [InlineData(-40f, 2f, Pointing.Down)]
    [InlineData(40f, 20f, Pointing.Around)]
    [InlineData(2f, 0f, Pointing.Around)] // for example carried on your back
    public void Points_up_or_down_only_when_a_friend_is_almost_straight_above_or_below(
        float up, float forward, Pointing pointing) =>
        Assert.Equal(pointing, Whereabouts.From(0f, up, forward, 1f).Pointing);

    [Fact]
    public void Same_spot_is_zero_metres()
    {
        Whereabouts friend = Whereabouts.From(0f, 0f, 0f, 1.6f);
        Assert.Equal(0, friend.Distance);
        Assert.Equal(0f, friend.Angle);
        Assert.False(friend.ShowsHeight);
    }

    [Fact]
    public void Only_the_pretend_climber_climbs_and_far_enough_to_show_height()
    {
        List<float> heights = Enumerable.Range(1, 1210)
            .Select(step => PretendFriend.Place(1, step * 0.1f).Up).ToList();
        Assert.Equal(0f, heights.Min());
        Assert.InRange(heights.Max(), 11.8f, 12f);
        Assert.Equal(0f, PretendFriend.Place(0, 7f).Up);
    }

    [Theory]
    [InlineData(0f, -25f, 0f, ", 40 m below you")]
    [InlineData(0f, 20f, 5f, ", 32 m above you")]
    [InlineData(0f, -5f, 20f, ", 33 m away")]
    [InlineData(0f, 0f, 2f, "")]
    public void Says_where_a_friend_is(float right, float up, float forward, string end) =>
        Assert.Equal(end, Whereabouts.From(right, up, forward, 1.6f).Description);

    [Theory]
    [InlineData(PointerShape.Arrow)]
    [InlineData(PointerShape.Chevrons)]
    [InlineData(PointerShape.Triangle)]
    public void Icons_have_a_white_shape_an_outline_and_clear_edges(PointerShape shape)
    {
        var pixels = (from x in Enumerable.Range(1, 64)
                      from y in Enumerable.Range(1, 64)
                      select PointerShapes.Pixel(shape, x, y, 64)).ToList();
        Assert.Contains(pixels, p => p.Brightness > 0.99f && p.Alpha > 0.99f);
        Assert.Contains(pixels, p => p.Brightness < 0.01f && p.Alpha > 0.99f);
        Assert.All(
            Enumerable.Range(1, 64),
            i => Assert.True(PointerShapes.Pixel(shape, i, 0, 64).Alpha < 0.01f
                && PointerShapes.Pixel(shape, 0, i, 64).Alpha < 0.01f));
    }
}
