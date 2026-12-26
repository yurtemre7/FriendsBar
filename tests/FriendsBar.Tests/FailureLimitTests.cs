using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class FailureLimitTests
{
    [Fact]
    public void Waits_before_trying_again()
    {
        var limit = new FailureLimit();
        Assert.False(limit.Blocks(100f));

        limit.Add(100f);

        Assert.False(limit.GaveUp);
        Assert.True(limit.Blocks(104f));
        Assert.False(limit.Blocks(105f));
    }

    [Fact]
    public void Gives_up_when_it_keeps_failing()
    {
        var limit = new FailureLimit();
        limit.Add(100f);
        limit.Add(105f);
        limit.Add(110f);

        Assert.True(limit.GaveUp);
        Assert.True(limit.Blocks(100000f));
    }

    [Fact]
    public void Forgets_failures_that_are_long_past()
    {
        var limit = new FailureLimit();
        for (float time = 0f; time < 6000f; time += 600f)
        {
            limit.Add(time);
        }

        Assert.False(limit.GaveUp);
        Assert.False(limit.Blocks(6000f));
    }
}
