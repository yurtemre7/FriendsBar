using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class AlertToneTests
{
    [Fact]
    public void Is_short_and_audible_and_never_too_loud_or_clicking()
    {
        float[] samples = AlertTone.Samples();
        Assert.InRange(samples.Length / (float)AlertTone.SampleRate, 0.1f, 0.5f);
        Assert.InRange(samples.Max(), 0.3f, 1f);
        Assert.InRange(samples.Min(), -1f, -0.3f);
        Assert.InRange(samples[0], -0.01f, 0.01f);
        Assert.InRange(samples[^1], -0.01f, 0.01f);
        Assert.All(samples.Zip(samples.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, -0.2f, 0.2f));
    }
}
