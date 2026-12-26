using System;
using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class OverheadSpotTests
{
    private const float Width = 1920f;
    private const float Height = 1080f;

    // The gap and a bar at the default size.
    private const float Headroom = 45f + 172f * 0.6f;

    // In the engine's units, measured from the eyes of someone as tall as the friend.
    private const float TagHeight = 1f;
    private const float BodyHeight = -0.6f;

    [Fact]
    public void Follows_the_name_tag_while_the_bar_fits()
    {
        ScreenSpot tag = Project(0.5f, TagHeight, 10f, pitch: 0f);

        Assert.Equal((tag.X, tag.Y), Spot(tag, Project(0.5f, BodyHeight, 10f, pitch: 0f)));
    }

    [Theory]
    [InlineData(1.2f, 0f)] // Right in front of you.
    [InlineData(4f, 20f)] // A few steps away while you look at the ground.
    [InlineData(1.5f, 40f)] // The name tag is far outside the view.
    [InlineData(0.5f, 60f)] // The name tag is behind the camera.
    public void Stays_on_screen_above_a_friend_in_view(float distance, float pitch)
    {
        ScreenSpot body = Project(0f, BodyHeight, distance, pitch);
        Assert.InRange(body.Y, 0f, Height);

        (float x, float y) = Assert.NotNull(Spot(Project(0f, TagHeight, distance, pitch), body));

        Assert.InRange(y, 0f, Height - Headroom + 0.01f);
        Assert.Equal(Width / 2f, x, 0.1f);
    }

    [Fact]
    public void Stays_above_a_friend_at_the_top_of_the_view()
    {
        ScreenSpot body = Project(0.3f, 1.9f, 3f, pitch: 0f);
        Assert.InRange(body.Y, Height - Headroom, Height);

        Assert.Equal((body.X, Height - Headroom), Spot(Project(0.3f, 3.5f, 3f, pitch: 0f), body));
    }

    [Fact]
    public void Does_not_jump_when_the_bar_reaches_the_top()
    {
        (float X, float Y)? before = null;
        for (float pitch = 0f; pitch < 35f; pitch += 0.1f)
        {
            (float x, float y) = Assert.NotNull(
                Spot(Project(1f, TagHeight, 4f, pitch), Project(1f, BodyHeight, 4f, pitch)));
            if (before is (float X, float Y) last)
            {
                Assert.InRange(MathF.Abs(x - last.X) + MathF.Abs(y - last.Y), 0f, 5f);
            }
            before = (x, y);
        }
    }

    [Fact]
    public void Leaves_the_screen_with_the_friend()
    {
        // Far above the view.
        (float _, float y) = Assert.NotNull(
            Spot(Project(0f, 6f, 3f, pitch: 0f), Project(0f, 4.4f, 3f, pitch: 0f)));
        Assert.True(y > Height);

        // Behind you.
        Assert.Null(Spot(Project(0f, TagHeight, -5f, pitch: 0f), Project(0f, BodyHeight, -5f, pitch: 0f)));
    }

    private static (float X, float Y)? Spot(ScreenSpot tag, ScreenSpot body) =>
        BarRules.OverheadSpot(tag, body, Width, Height, Headroom);

    /// <summary>Like the game's camera with its default field of view, looking down by the pitch.</summary>
    private static ScreenSpot Project(float right, float up, float forward, float pitch)
    {
        float angle = pitch * MathF.PI / 180f;
        float depth = forward * MathF.Cos(angle) - up * MathF.Sin(angle);
        float height = forward * MathF.Sin(angle) + up * MathF.Cos(angle);
        float focal = Height / 2f / MathF.Tan(35f * MathF.PI / 180f);
        return new ScreenSpot(Width / 2f + focal * right / depth, Height / 2f + focal * height / depth, depth);
    }
}
