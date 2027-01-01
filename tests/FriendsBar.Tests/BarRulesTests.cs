using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class BarRulesTests
{
    [Theory]
    [InlineData(BarPlacement.Corner, BarPlacement.Overhead)]
    [InlineData(BarPlacement.Overhead, BarPlacement.Both)]
    [InlineData(BarPlacement.Both, BarPlacement.Off)]
    [InlineData(BarPlacement.Off, BarPlacement.Corner)]
    public void Switch_key_steps_through_every_placement(BarPlacement from, BarPlacement to) =>
        Assert.Equal(to, BarRules.Next(from));

    [Theory]
    [InlineData(BarPlacement.Off, false, false)]
    [InlineData(BarPlacement.Corner, true, false)]
    [InlineData(BarPlacement.Overhead, false, true)]
    [InlineData(BarPlacement.Both, true, true)]
    public void Placement_decides_which_views_show(BarPlacement placement, bool corner, bool overhead)
    {
        Assert.Equal(corner, BarRules.ShowsCorner(placement));
        Assert.Equal(overhead, BarRules.ShowsOverhead(placement));
    }

    [Theory]
    [InlineData(false, false, true)] // a friend
    [InlineData(false, true, false)] // the friend being spectated
    [InlineData(true, true, false)] // yourself
    [InlineData(true, false, false)] // yourself while spectating a friend
    public void Lists_friends_but_not_you_or_whoever_the_main_bar_shows(
        bool isLocal, bool isObserved, bool listed) =>
        Assert.Equal(listed, BarRules.IsListed(isLocal, isObserved));

    [Fact]
    public void Dead_wins_over_passed_out()
    {
        Assert.Equal(FriendState.Dead, BarRules.StateOf(dead: true, passedOut: true));
        Assert.Equal(FriendState.PassedOut, BarRules.StateOf(dead: false, passedOut: true));
        Assert.Equal(FriendState.Fine, BarRules.StateOf(dead: false, passedOut: false));
    }

    [Fact]
    public void Label_names_the_state()
    {
        Assert.Equal("Mika", BarRules.Label("Mika", FriendState.Fine));
        Assert.Equal("Mika (passed out)", BarRules.Label("Mika", FriendState.PassedOut));
        Assert.Equal("Mika (dead)", BarRules.Label("Mika", FriendState.Dead));
    }

    [Theory]
    [InlineData(10f, FriendState.Fine, true)]
    [InlineData(30f, FriendState.Fine, true)]
    [InlineData(31f, FriendState.Fine, false)]
    [InlineData(10f, FriendState.PassedOut, true)]
    [InlineData(10f, FriendState.Dead, false)]
    public void Overhead_needs_range_and_a_living_friend(float distance, FriendState state, bool shown) =>
        Assert.Equal(shown, BarRules.ShowsAboveHead(distance, 30f, state));

    [Fact]
    public void Fill_width_never_goes_negative()
    {
        Assert.Equal(300f, BarRules.FillWidth(0.5f, 600f, 0f));
        Assert.Equal(0f, BarRules.FillWidth(0f, 600f, -5f));
    }

    [Fact]
    public void Status_is_hidden_when_empty_and_keeps_a_minimum_width()
    {
        Assert.Equal(0f, BarRules.StatusWidth(0.01f, 600f, 30f));
        Assert.Equal(30f, BarRules.StatusWidth(0.025f, 600f, 30f));
        Assert.Equal(300f, BarRules.StatusWidth(0.5f, 600f, 30f));
    }

    [Fact]
    public void Outline_only_grows_past_a_full_bar()
    {
        Assert.Equal(614f, BarRules.OutlineWidth(0.3f, 600f));
        Assert.Equal(734f, BarRules.OutlineWidth(1.2f, 600f));
    }

    [Fact]
    public void Extra_outline_fits_its_content_or_the_whole_bar_when_petrified()
    {
        Assert.Equal(20f, BarRules.ExtraOutlineWidth(0f, 600f, petrified: false));
        Assert.Equal(312f, BarRules.ExtraOutlineWidth(300f, 600f, petrified: false));
        Assert.Equal(612f, BarRules.ExtraOutlineWidth(300f, 600f, petrified: true));
    }

    [Theory]
    [InlineData(ScreenCorner.TopLeft, 30f, -230f)]
    [InlineData(ScreenCorner.TopRight, -30f, -230f)]
    [InlineData(ScreenCorner.BottomLeft, 30f, 460f)]
    [InlineData(ScreenCorner.BottomRight, -30f, 460f)]
    public void Rows_stack_away_from_the_corner_and_clear_the_games_own_hud(
        ScreenCorner corner, float x, float y) =>
        Assert.Equal((x, y), BarRules.CornerOffset(corner, row: 2, rowHeight: 100f));

    [Theory]
    [InlineData(ScreenCorner.TopLeft, 0f, false)]
    [InlineData(ScreenCorner.TopLeft, 90f, true)]
    [InlineData(ScreenCorner.TopRight, 90f, false)]
    [InlineData(ScreenCorner.BottomLeft, 90f, false)]
    public void The_list_moves_only_out_of_the_way_of_messages(ScreenCorner corner, float depth, bool moves)
    {
        float room = BarRules.RoomForMessages(corner, depth);
        Assert.Equal(moves, room > 0f);
        if (moves)
        {
            (_, float y) = BarRules.CornerOffset(corner, row: 0, rowHeight: 100f);
            Assert.True(-y + room > depth);
        }
    }

    [Theory]
    [InlineData(0.64f, 1f, 0f, "64%")]
    [InlineData(0.64f, 0.8f, 0f, "64 / 80%")] // effects take up 20% of the bar
    [InlineData(0.64f, 0.8f, 0.255f, "64 / 80%  +26%")]
    [InlineData(1f, 1f, 0.2f, "100%  +20%")]
    [InlineData(0f, 0f, 0f, "0 / 0%")]
    [InlineData(-0.1f, 1f, 0.001f, "0%")]
    public void Percentages_are_measured_against_the_whole_bar(
        float stamina, float maxStamina, float extra, string expected) =>
        Assert.Equal(expected, BarRules.Percentages(stamina, maxStamina, extra, FriendState.Fine));

    [Fact]
    public void Dead_friends_have_no_percentages() =>
        Assert.Equal("", BarRules.Percentages(0.5f, 1f, 0f, FriendState.Dead));

    [Theory]
    [InlineData(0.3f, "30")]
    [InlineData(0.025f, "3")]
    [InlineData(1.2f, "120")]
    public void Status_numbers_leave_out_the_percent_sign_to_fit(float amount, string expected) =>
        Assert.Equal(expected, BarRules.StatusNumber(amount));
}
