using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class PretendSceneTests
{
    private const int StatusCount = 15;

    private static IEnumerable<PreviewScene> Scenes =>
        Enum.GetValues<PreviewScene>().Where(scene => scene != PreviewScene.Tour);

    private static List<string> Messages(PreviewScene scene)
    {
        var watch = new StateWatch<int>();
        List<string> messages = [];
        for (int step = 0; step < 100; step++)
        {
            float age = step * 0.1f;
            messages.AddRange(watch.Update(age, Enumerable.Range(0, PretendScene.Friends)
                .Select(index => (index, PretendScene.Values(scene, index, age, StatusCount), (Whereabouts?)null)))
                .Select(news => news.Text));
        }
        return messages;
    }

    [Fact]
    public void Every_scene_has_a_number_and_a_title()
    {
        Assert.Equal(PretendScene.Count, Enum.GetValues<PreviewScene>().Length);
        Assert.Equal(PretendScene.Count, Enum.GetValues<PreviewScene>().Select(PretendScene.Title).Distinct().Count());
    }

    [Fact]
    public void Next_goes_through_all_scenes_and_back_to_the_tour()
    {
        PreviewScene scene = PreviewScene.Tour;
        var seen = new HashSet<PreviewScene>();
        while (seen.Add(scene))
        {
            scene = PretendScene.Next(scene);
        }
        Assert.Equal(PretendScene.Count, seen.Count);
        Assert.Equal(PreviewScene.Tour, scene);
    }

    [Fact]
    public void Values_are_ones_the_game_could_have()
    {
        foreach (PreviewScene scene in Scenes)
        {
            foreach (float age in new[] { 0f, 1.9f, 2.1f, 60f })
            {
                for (int index = 0; index < PretendScene.Friends; index++)
                {
                    FriendValues values = PretendScene.Values(scene, index, age, StatusCount);
                    Assert.InRange(values.StatusSum, 0f, 2f);
                    Assert.Equal(Math.Max(0f, 1f - values.StatusSum), values.MaxStamina, 3);
                    Assert.Equal(values.State == FriendState.PassedOut, values.Rescue != null);
                    Assert.True(values.State != FriendState.PassedOut || values.StatusSum >= 1f);
                }
            }
        }
    }

    [Theory]
    [InlineData(PreviewScene.Climbing)]
    [InlineData(PreviewScene.NeedsHelp, "Mika is about to pass out", "Mika passed out")]
    [InlineData(PreviewScene.Carried, "Ben is carrying Mika")]
    [InlineData(PreviewScene.LastSeconds)]
    [InlineData(PreviewScene.HelpIsComing)]
    [InlineData(PreviewScene.CarriesYou)]
    [InlineData(PreviewScene.Ping)]
    [InlineData(PreviewScene.BigFall)]
    public void Each_scene_has_its_messages(PreviewScene scene, params string[] messages) =>
        Assert.Equal(messages, Messages(scene));

    [Fact]
    public void A_friend_in_need_shows_what_helps()
    {
        FriendValues values = PretendScene.Values(PreviewScene.NeedsHelp, 0, 10f, StatusCount);
        Assert.Equal("43 s", values.Rescue?.Text);
        Assert.Equal("heal 20 to wake", values.Rescue?.Advice(values.StatusSum));
    }

    [Fact]
    public void The_last_seconds_are_urgent_and_come_first()
    {
        FriendValues mika = PretendScene.Values(PreviewScene.LastSeconds, 0, 10f, StatusCount);
        FriendValues noa = PretendScene.Values(PreviewScene.LastSeconds, 2, 10f, StatusCount);
        Assert.True(mika.Rescue!.Value.Urgent);
        Assert.Equal("zombie in 24 s", noa.Rescue?.Text);
        Assert.True(Rescue.Rank(mika.Rescue) < Rescue.Rank(noa.Rescue));
    }

    /// <summary>From a few seconds after the start, and then for at least two minutes.</summary>
    [Theory]
    [InlineData(PreviewScene.HelpIsComing, HelpKind.GettingCloser)]
    public void Help_keeps_getting_closer(PreviewScene scene, HelpKind expected)
    {
        var watch = new HelpWatch<int>();
        for (float age = 0f; age < 100f; age += 0.05f)
        {
            PretendPlace place = PretendScene.Place(scene, 1, age);
            HelpLine? line = watch.Update(
                age, default, [(1, "Ben", true, new System.Numerics.Vector3(place.Right, 0f, place.Ahead) * 1.6f)]);
            if (age > 3f)
            {
                Assert.Equal(expected, line?.Kind);
            }
        }
    }

    [Fact]
    public void A_fall_ends_on_the_ground()
    {
        Assert.True(PretendScene.Place(PreviewScene.BigFall, 2, 0f).Up * 1.6f > 42f);
        Assert.True(PretendScene.Place(PreviewScene.BigFall, 2, 1.99f).Up < 1f);
        Assert.Equal(0f, PretendScene.Place(PreviewScene.BigFall, 2, 2f).Up);
    }
}
