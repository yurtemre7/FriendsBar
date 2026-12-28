using System.Collections.Generic;

namespace FriendsBar.FriendBars;

/// <summary>Notices when friends pass out or die.</summary>
public sealed class StateWatch<TFriend> where TFriend : notnull
{
    private Dictionary<TFriend, FriendState> known = [];

    /// <summary>
    /// Compares everyone with the last time. A friend who wasn't there then has no news yet, so joining
    /// a lobby or no longer spectating someone doesn't repeat what happened before.
    /// </summary>
    /// <returns>A message for each friend who got worse.</returns>
    public List<string> Update(IEnumerable<(TFriend Friend, string Name, FriendState State)> friends)
    {
        var current = new Dictionary<TFriend, FriendState>();
        List<string> news = [];
        foreach ((TFriend friend, string name, FriendState state) in friends)
        {
            current[friend] = state;
            if (known.TryGetValue(friend, out FriendState before) && state > before)
            {
                news.Add($"{WithoutTags(name)} {(state == FriendState.Dead ? "died" : "passed out")}");
            }
        }
        known = current;
        return news;
    }

    /// <summary>The game's message list applies formatting tags, and names are other people's text.</summary>
    private static string WithoutTags(string name) => name.Replace("<", "").Replace(">", "");
}
