using System.Globalization;
using FriendsBar.FriendBars;
using Xunit;

namespace FriendsBar.Tests;

public class ItemWeightTests
{
    [Theory]
    [InlineData(1, "Coconut (2.5kg)")]
    [InlineData(2, "Coconut (5kg)")]
    [InlineData(3, "Coconut (7.5kg)")]
    [InlineData(8, "Coconut (20kg)")]
    public void A_kilogram_is_a_percent_of_the_bar(int units, string expected) =>
        Assert.Equal(expected, ItemWeight.Label("Coconut", units));

    [Fact]
    public void An_item_that_weighs_nothing_keeps_just_its_name() =>
        Assert.Equal("Bugle", ItemWeight.Label("Bugle", 0));

    [Fact]
    public void An_item_that_makes_you_lighter_has_a_minus() =>
        Assert.Equal("Balloon (-2.5kg)", ItemWeight.Label("Balloon", -1));

    [Fact]
    public void Decimals_look_the_same_on_every_computer()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal("Coconut (2.5kg)", ItemWeight.Label("Coconut", 1));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
