using System.Globalization;

namespace FriendsBar.FriendBars;

/// <summary>How an item's weight is written after its name.</summary>
public static class ItemWeight
{
    // The game takes 0.025 of the bar for each unit an item weighs.
    private const float PercentPerUnit = 2.5f;

    /// <summary>
    /// In percent of the whole bar, like the number in the bar's weight segment. That one is rounded, but
    /// here a light item's half percent matters.
    /// </summary>
    public static string Label(string name, int units) =>
        $"{name} (weight {(units * PercentPerUnit).ToString("0.#", CultureInfo.InvariantCulture)})";
}
