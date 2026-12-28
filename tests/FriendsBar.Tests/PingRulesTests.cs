using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class PingRulesTests
{
    [Theory]
    [InlineData(500f, 400f, 5f, true)]
    [InlineData(500f, 400f, -5f, false)]
    [InlineData(-1f, 400f, 5f, false)]
    [InlineData(500f, 1081f, 5f, false)]
    public void Only_a_spot_on_the_screen_and_in_front_is_in_view(float x, float y, float depth, bool inView) =>
        Assert.Equal(inView, PingRules.IsInView(new ScreenSpot(x, y, depth), 1920f, 1080f));

    // Right, up and forward of the camera, then which way to turn.
    [Theory]
    [InlineData(1f, 0f, 0f, 0f, 1f, 0f)]
    [InlineData(-1f, 0f, 0f, 0f, -1f, 0f)]
    [InlineData(0.01f, 0f, -1f, 0f, 1f, 0f)]
    [InlineData(-0.01f, 0f, -1f, 0f, -1f, 0f)]
    [InlineData(0f, 1f, 0f, 0f, 0f, 1f)]
    [InlineData(0f, -1f, 0f, 0f, 0f, -1f)]
    [InlineData(0f, 0f, 1f, -60f, 0f, 1f)]
    public void Points_the_way_the_player_has_to_turn(
        float right, float up, float forward, float cameraPitch, float x, float y)
    {
        (float turnX, float turnY) = PingRules.Turn(right, up, forward, cameraPitch);
        Assert.Equal(x, turnX, 2);
        Assert.Equal(y, turnY, 2);
    }

    [Fact]
    public void A_ping_straight_up_does_not_pull_the_hint_sideways() =>
        Assert.Equal(0f, PingRules.Turn(0.01f, 10f, -0.01f, 0f).X, 1);

    [Theory]
    [InlineData(0f, 1f, 0f)]
    [InlineData(1f, 0f, 90f)]
    [InlineData(0f, -1f, 180f)]
    [InlineData(-1f, 0f, -90f)]
    public void Arrow_angle_is_clockwise_from_up(float x, float y, float angle) =>
        Assert.Equal(angle, PingRules.Angle((x, y)), 2);

    [Fact]
    public void Hint_stays_away_from_the_screens_edges_and_corners()
    {
        for (int degrees = 0; degrees < 360; degrees += 5)
        {
            float radians = degrees * MathF.PI / 180f;
            (float x, float y) = PingRules.EdgeSpot((MathF.Cos(radians), MathF.Sin(radians)), 1920f, 1080f);
            Assert.InRange(x, 150f, 1770f);
            Assert.InRange(y, 150f, 930f);
            Assert.False(x < 480f && y > 860f, "over the friends list");
        }
        Assert.True(PingRules.EdgeSpot((1f, 0f), 1920f, 1080f).X > 1700f);
        Assert.True(PingRules.EdgeSpot((0f, 1f), 1920f, 1080f).Y > 900f);
    }

    [Theory]
    [InlineData(true, false, true)] // Out of view: the hint sits at the edge.
    [InlineData(true, true, false)]
    [InlineData(false, true, true)] // The game's marker is gone, so the hint shows the spot.
    public void Leaves_a_ping_to_the_games_marker_while_that_can_be_seen(
        bool hasMarker, bool inView, bool shows) =>
        Assert.Equal(shows, PingRules.ShowsHint(missed: true, age: 1f, hasMarker, inView));

    [Fact]
    public void A_ping_that_was_in_view_from_the_start_needs_no_hint() =>
        Assert.False(PingRules.ShowsHint(missed: false, age: 1f, hasMarker: true, inView: false));

    [Fact]
    public void Hint_fades_out_and_ends()
    {
        Assert.Equal(1f, PingRules.Alpha(0f));
        Assert.Equal(1f, PingRules.Alpha(4f));
        Assert.InRange(PingRules.Alpha(5.5f), 0.1f, 0.9f);
        Assert.False(PingRules.ShowsHint(missed: true, age: 6f, hasMarker: false, inView: false));
    }

    [Fact]
    public void Hint_starts_larger_to_catch_the_eye()
    {
        Assert.True(PingRules.Pop(0f) > 1.3f);
        Assert.Equal(1f, PingRules.Pop(1f));
    }

    [Fact]
    public void Hints_in_the_same_place_are_stacked()
    {
        List<(float X, float Y)> placed = [];
        for (int i = 0; i < 3; i++)
        {
            placed.Add(PingRules.Free((1700f, 540f + i), placed, width: 300f, height: 100f));
        }
        Assert.Equal((1700f, 540f), placed[0]);
        Assert.All(
            placed.SelectMany((a, i) => placed.Skip(i + 1).Select(b => Math.Abs(a.Y - b.Y))),
            gap => Assert.True(gap >= 100f));
        Assert.Equal((200f, 540f), PingRules.Free((200f, 540f), placed, 300f, 100f));
    }
}
