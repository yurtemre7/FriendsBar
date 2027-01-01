using System.Collections.Generic;

namespace FriendsBar.FriendBars;

/// <summary>A message about a friend.</summary>
/// <param name="Good">Bad news gets a warning colour and a sound.</param>
public readonly record struct News(string Text, bool Good);

/// <summary>Follows friends from being about to pass out until they are awake again or dead.</summary>
public sealed class StateWatch<TFriend> where TFriend : notnull
{
    // The game lets a friend pass out once their effects have filled the bar for about 5 seconds.
    private const float Full = 0.99f;
    private const float NoLongerFull = 0.9f;

    // Long enough to skip short peaks, and early enough to help.
    private const float SteadyFor = 1f;

    private sealed class Known
    {
        internal FriendState State;
        internal bool Turning;
        internal string? Carrier;
        internal float? FullSince;
        internal bool Warned;
    }

    private Dictionary<TFriend, Known> known = [];

    /// <summary>Forgets everyone, so the next update has no news.</summary>
    public void Clear() => known.Clear();

    /// <summary>
    /// Compares everyone with the last time. A friend who wasn't there then has no news yet, so joining
    /// a lobby or no longer spectating someone doesn't repeat what happened before.
    /// </summary>
    public List<News> Update(
        float now, IEnumerable<(TFriend Friend, FriendValues Values, Whereabouts? Place)> friends)
    {
        var current = new Dictionary<TFriend, Known>();
        List<News> news = [];
        foreach ((TFriend friend, FriendValues values, Whereabouts? place) in friends)
        {
            if (known.TryGetValue(friend, out Known before))
            {
                Compare(before, now, values, place, news);
            }
            else
            {
                before = new Known { Carrier = values.CarriedBy, Warned = values.StatusSum > Full };
            }
            before.State = values.State;
            before.Turning = values.Rescue is { Turning: true };
            current[friend] = before;
        }
        known = current;
        return news;
    }

    private static void Compare(
        Known before, float now, FriendValues values, Whereabouts? place, List<News> news)
    {
        string name = BarRules.WithoutTags(values.Name);
        if (values.State > before.State)
        {
            news.Add(new News(
                values.State == FriendState.PassedOut ? $"{name} passed out{place?.Description}"
                : before.Turning ? $"{name} turned into a zombie"
                : $"{name} died",
                Good: false));
            before.Carrier = null;
        }
        else if (values.State == FriendState.Fine && before.State == FriendState.PassedOut)
        {
            news.Add(new News($"{name} is awake again", Good: true));
        }

        // Once for each carrier, so putting the friend down to rest isn't news.
        if (values.CarriedBy != null && values.CarriedBy != before.Carrier)
        {
            news.Add(new News($"{BarRules.WithoutTags(values.CarriedBy)} is carrying {name}", Good: true));
            before.Carrier = values.CarriedBy;
        }

        Warn(before, now, values, name, news);
    }

    private static void Warn(Known before, float now, FriendValues values, string name, List<News> news)
    {
        float sum = values.StatusSum;
        if (values.State != FriendState.Fine || !values.CanPassOut || sum <= Full)
        {
            before.FullSince = null;
            before.Warned &= values.State == FriendState.Fine && sum > NoLongerFull;
            return;
        }

        before.FullSince ??= now;
        if (!before.Warned && now - before.FullSince >= SteadyFor)
        {
            before.Warned = true;
            news.Add(new News($"{name} is about to pass out", Good: false));
        }
    }
}
