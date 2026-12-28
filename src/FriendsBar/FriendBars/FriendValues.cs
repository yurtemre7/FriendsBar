using System.Linq;

namespace FriendsBar.FriendBars;

/// <summary>What one bar shows. Amounts are shares of the whole bar, so 1 is a full one.</summary>
/// <param name="Statuses">Indexed by the game's status type.</param>
/// <param name="Rescue">Only while passed out.</param>
public readonly record struct FriendValues(
    string Name,
    FriendState State,
    float Stamina,
    float MaxStamina,
    float Extra,
    float Petrify,
    float[] Statuses,
    bool Shielded = false,
    bool SafeFromHunger = false,
    Rescue? Rescue = null)
{
    public float StatusSum => Statuses.Sum();
}
