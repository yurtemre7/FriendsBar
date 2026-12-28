using System.Globalization;

namespace FriendsBar.FriendBars;

/// <summary>How an item's weight is written after its name.</summary>
public static class ItemWeight
{
    // The game has no kilograms. It takes 2.5% of the bar for each unit an item weighs, and one percent
    // is called a kilogram here.
    private const float KilogramsPerUnit = 2.5f;

    /// <summary>
    /// The same number as the percentage of the whole bar it takes up, like the one in the bar's weight segment. That one is rounded, but
    /// here a light item's half kilogram matters.
    /// </summary>
    public static string Label(string name, int units) =>
        $"{name} ({(units * KilogramsPerUnit).ToString("0.#", CultureInfo.InvariantCulture)}kg)";
}
