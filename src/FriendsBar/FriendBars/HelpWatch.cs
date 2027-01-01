using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace FriendsBar.FriendBars;

public enum HelpKind
{
    Nearest,
    GettingCloser,
    Beside,
    Carrying,

    /// <summary>Everyone else has passed out or died.</summary>
    NobodyAwake,
}

/// <summary>What you read while you're passed out.</summary>
/// <param name="Distance">In the game's metres, in a straight line.</param>
/// <param name="TimeRuns">Only matters while carried: turning into a zombie isn't stopped by it.</param>
public readonly record struct HelpLine(HelpKind Kind, string Name = "", int Distance = 0, bool TimeRuns = false)
{
    public bool Hopeful => Kind is HelpKind.GettingCloser or HelpKind.Beside or HelpKind.Carrying;

    public string Text => Kind switch
    {
        HelpKind.Nearest => $"{Name} is nearest, {Distance} m",
        HelpKind.GettingCloser => $"{Name} is getting closer, {Distance} m",
        HelpKind.Beside => $"{Name} is beside you",
        HelpKind.Carrying => $"{Name} is carrying you",
        _ => "Nobody is awake to help",
    };

    public string Detail => Kind != HelpKind.Carrying ? ""
        : TimeRuns ? "Your time is still running" : "Your time is paused";
}

/// <summary>
/// Picks the friend to tell a passed-out player about. It sees only where friends are, not what they plan,
/// so it says that someone is getting closer, never that they are coming. Lengths are in the game's metres.
/// </summary>
public sealed class HelpWatch<TFriend> where TFriend : notnull
{
    // Turning on takes a clear approach, and turning off takes more, so the line doesn't flicker.
    private const float Approach = 3f;
    private const float Window = 5f;
    private const float Retreat = 5f;
    private const float Patience = 8f;
    private const float Progress = 0.5f;

    private const float BesideFrom = 4f;
    private const float BesideUntil = 6f;

    // Another friend takes over the line only when they are clearly nearer.
    private const float ClearlyNearer = 5f;

    // Further than anyone moves between two frames, so they were moved by the game.
    private const float Jump = 10f;

    private const float SampleEvery = 0.25f;

    private sealed class Track
    {
        internal string Name = "";
        internal Vector3 Position;
        internal float Distance;

        /// <summary>The distance if only the friend had moved. Sliding towards someone isn't help coming.</summary>
        internal float Walked;

        internal readonly Queue<(float Time, float Walked)> Samples = [];
        internal float LastSample = float.NegativeInfinity;
        internal bool Closer;
        internal float Best;
        internal float BestAt;
        internal bool Beside;

        internal HelpKind Kind => Beside ? HelpKind.Beside : Closer ? HelpKind.GettingCloser : HelpKind.Nearest;

        internal void Restart(Vector3 position, float distance)
        {
            Position = position;
            Walked = distance;
            Samples.Clear();
            LastSample = float.NegativeInfinity;
            Closer = false;
        }
    }

    private Dictionary<TFriend, Track> tracks = [];
    private TFriend? told;
    private bool hasTold;

    /// <summary>For when you're awake again.</summary>
    public void Clear()
    {
        tracks.Clear();
        hasTold = false;
    }

    /// <returns>Null when there is nobody else.</returns>
    public HelpLine? Update(
        float now, Vector3 you, IEnumerable<(TFriend Friend, string Name, bool Awake, Vector3 Position)> friends)
    {
        bool alone = true;
        var current = new Dictionary<TFriend, Track>();
        foreach ((TFriend friend, string name, bool awake, Vector3 position) in friends)
        {
            alone = false;
            if (!awake)
            {
                continue;
            }

            float distance = Vector3.Distance(position, you);
            if (!tracks.TryGetValue(friend, out Track track))
            {
                track = new Track();
                track.Restart(position, distance);
            }
            track.Name = name;
            track.Distance = distance;
            Follow(track, now, you, position);
            current[friend] = track;
        }
        tracks = current;

        if (alone)
        {
            hasTold = false;
            return null;
        }
        if (tracks.Count == 0)
        {
            hasTold = false;
            return new HelpLine(HelpKind.NobodyAwake);
        }

        Track chosen = Choose();
        return new HelpLine(
            chosen.Kind, chosen.Name, (int)Math.Round(chosen.Distance, MidpointRounding.AwayFromZero));
    }

    private static void Follow(Track track, float now, Vector3 you, Vector3 position)
    {
        if (Vector3.Distance(track.Position, position) > Jump)
        {
            track.Restart(position, track.Distance);
        }
        track.Walked += track.Distance - Vector3.Distance(track.Position, you);
        track.Position = position;

        track.Beside = track.Distance <= (track.Beside ? BesideUntil : BesideFrom);

        if (now - track.LastSample >= SampleEvery)
        {
            track.LastSample = now;
            track.Samples.Enqueue((now, track.Walked));
        }
        while (track.Samples.Count > 0 && now - track.Samples.Peek().Time > Window)
        {
            track.Samples.Dequeue();
        }

        if (!track.Closer)
        {
            if (track.Samples.Count > 0 && track.Samples.Max(sample => sample.Walked) - track.Walked >= Approach)
            {
                track.Closer = true;
                track.Best = track.Walked;
                track.BestAt = now;
            }
            return;
        }

        if (track.Best - track.Walked >= Progress)
        {
            track.Best = track.Walked;
            track.BestAt = now;
        }
        else if (track.Walked - track.Best > Retreat || now - track.BestAt > Patience)
        {
            track.Closer = false;
            track.Samples.Clear();
        }
    }

    private Track Choose()
    {
        KeyValuePair<TFriend, Track> best = tracks
            .OrderByDescending(pair => pair.Value.Kind)
            .ThenBy(pair => pair.Value.Distance)
            .First();
        if (hasTold
            && tracks.TryGetValue(told!, out Track last)
            && last.Kind == best.Value.Kind
            && best.Value.Distance > last.Distance - ClearlyNearer)
        {
            return last;
        }

        told = best.Key;
        hasTold = true;
        return best.Value;
    }
}
