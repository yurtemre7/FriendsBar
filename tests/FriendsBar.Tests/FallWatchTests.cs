using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class FallWatchTests
{
    private const float Step = 0.02f;

    private readonly FallWatch watch = new();
    private readonly List<float> falls = [];
    private float time = 100f;
    private float height = 200f;

    private void Add(float? fall)
    {
        if (fall is float metres)
        {
            falls.Add(metres);
        }
    }

    private void Move(float seconds, float downSpeed)
    {
        for (float passed = 0f; passed < seconds - Step / 2f; passed += Step)
        {
            time += Step;
            height -= downSpeed * Step;
            Add(watch.Update(time, height, downSpeed));
        }
    }

    /// <summary>Speeds up like something dropped, then stops dead.</summary>
    private void Drop(float metres)
    {
        const float Gravity = 30f;
        float bottom = height - metres;
        float speed = 0f;
        while (height > bottom)
        {
            time += Step;
            speed += Gravity * Step;
            height = Math.Max(bottom, height - speed * Step);
            Add(watch.Update(time, height, speed));
        }
    }

    [Theory]
    [InlineData(5f)]
    [InlineData(43f)]
    [InlineData(120f)]
    public void Measures_a_fall_from_the_edge_to_the_ground(float metres)
    {
        Move(1f, 0f);
        Drop(metres);
        Move(2f, 0f);
        Assert.Equal(metres, Assert.Single(falls), 1f);
    }

    [Fact]
    public void Measures_from_the_highest_point_after_flying_up()
    {
        Move(2f, -20f);
        Drop(40f);
        Move(2f, 0f);
        Assert.Equal(40f, Assert.Single(falls), 1f);
    }

    [Fact]
    public void Counts_tumbling_over_a_ledge_as_one_fall()
    {
        Move(1f, 0f);
        Drop(20f);
        Move(0.2f, 0f);
        Drop(30f);
        Move(2f, 0f);
        Assert.Equal(50f, Assert.Single(falls), 1f);
    }

    [Fact]
    public void Counts_falls_apart_when_someone_stood_in_between()
    {
        Move(1f, 0f);
        Drop(20f);
        Move(1.5f, 0f);
        Drop(30f);
        Move(2f, 0f);
        Assert.Equal(2, falls.Count);
        Assert.Equal(20f, falls[0], 1f);
        Assert.Equal(30f, falls[1], 1f);
    }

    [Fact]
    public void Leaves_out_climbing_down_and_floating_down()
    {
        Move(30f, 4f);
        Assert.Empty(falls);
    }

    [Fact]
    public void Stops_measuring_once_a_fall_is_slowed_down()
    {
        Move(1f, 0f);
        Drop(20f);
        Move(20f, 4f);
        Assert.Equal(20f, Assert.Single(falls), 3f);
    }

    [Fact]
    public void Ends_a_fall_early_when_told_to_stop()
    {
        Move(1f, 0f);
        Drop(40f);
        Assert.Equal(40f, watch.Stop()!.Value, 1f);
        Assert.Null(watch.Stop());
    }

    [Fact]
    public void Leaves_out_being_put_somewhere_else()
    {
        Move(1f, 0f);
        height -= 300f;
        Drop(10f);
        Move(2f, 0f);
        Assert.Equal(10f, Assert.Single(falls), 1f);
    }

    [Fact]
    public void Leaves_out_being_put_somewhere_else_during_a_fall()
    {
        Move(1f, 0f);
        Drop(40f);
        height -= 300f;
        Drop(10f);
        Move(2f, 0f);
        Assert.Equal([40, 10], falls.Select(fall => (int)Math.Round(fall)));
    }
}
