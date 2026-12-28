using System.Globalization;
using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class ItemWeightTests
{
    [Theory]
    [InlineData(1, "Coconut (weight 2.5)")]
    [InlineData(2, "Coconut (weight 5)")]
    [InlineData(3, "Coconut (weight 7.5)")]
    [InlineData(8, "Coconut (weight 20)")]
    public void Weight_is_in_percent_of_the_bar(int units, string expected) =>
        Assert.Equal(expected, ItemWeight.Label("Coconut", units));

    [Fact]
    public void An_item_that_weighs_nothing_says_so() =>
        Assert.Equal("Balloon (weight 0)", ItemWeight.Label("Balloon", 0));

    [Fact]
    public void An_item_that_makes_you_lighter_has_a_minus() =>
        Assert.Equal("Balloon (weight -2.5)", ItemWeight.Label("Balloon", -1));

    [Fact]
    public void Decimals_look_the_same_on_every_computer()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal("Coconut (weight 2.5)", ItemWeight.Label("Coconut", 1));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
