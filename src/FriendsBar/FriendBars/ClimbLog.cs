using System;
using System.Collections.Generic;
using System.Linq;

namespace FriendsBar.FriendBars;

/// <summary>What one scout is doing right now. Heights and speeds are in the game's metres.</summary>
/// <param name="CanFall">False while something else moves them, such as a friend's back or a teleport.</param>
public readonly record struct ScoutMoment(
    string Name, FriendState State, float Height, float DownSpeed, bool CanFall, bool Carrying);

/// <summary>Remembers what happened to everyone during a climb, for messages and the awards after it.</summary>
public sealed class ClimbLog<TScout> where TScout : notnull
{
    // In the game's metres.
    private const int BigFall = 15;

    private const float WorthwhileCarry = 10f;

    private readonly Dictionary<TScout, Tally> tallies = [];

    /// <returns>Big falls that have just ended.</returns>
    public List<(TScout Scout, string Name, int Metres)> Update(
        float time, IEnumerable<(TScout Scout, ScoutMoment Now)> scouts)
    {
        List<(TScout, string, int)> falls = [];
        foreach ((TScout scout, ScoutMoment now) in scouts)
        {
            if (!tallies.TryGetValue(scout, out Tally tally))
            {
                // What happened to them before isn't known.
                tallies[scout] = tally = new Tally { State = now.State, Time = time };
            }

            int metres = (int)Math.Round(tally.Update(time, now) ?? 0f);
            if (metres >= BigFall)
            {
                tally.BiggestFall = Math.Max(tally.BiggestFall, metres);
                falls.Add((scout, now.Name, metres));
            }
        }
        return falls;
    }

    /// <summary>Forgets everything, for the next climb.</summary>
    public void Clear() => tallies.Clear();

    /// <summary>
    /// One line for each scout: something they did more than all the others, or else how they got through.
    /// </summary>
    public List<string> Awards(IReadOnlyList<TScout> scouts)
    {
        List<Tally> compared = scouts
            .Select(scout => tallies.TryGetValue(scout, out Tally tally) ? tally : new Tally()).ToList();
        var awards = new string?[compared.Count];

        Give(tally => tally.BiggestFall, metres => $"Biggest fall: {metres} m");
        if (compared.Count > 1)
        {
            Give(tally => tally.Carried >= WorthwhileCarry ? (int)Math.Round(tally.Carried) : 0,
                seconds => $"Carried friends longest: {Duration(seconds)}");
            Give(tally => tally.PassedOut, count => $"Passed out most: {Times(count)}");
            Give(tally => tally.Died, count => $"Died most: {Times(count)}");
        }

        return compared.Select((tally, index) => awards[index] ?? HowItWent(tally)).ToList();

        void Give(Func<Tally, int> score, Func<int, string> award)
        {
            int most = compared.Select(score).DefaultIfEmpty().Max();
            if (most > 0 && compared.Count(tally => score(tally) == most) == 1)
            {
                // Someone who already has an award keeps that one, since second place isn't the most.
                awards[compared.FindIndex(tally => score(tally) == most)] ??= award(most);
            }
        }
    }

    private static string HowItWent(Tally tally) =>
        tally.PassedOut > 0 ? $"Passed out {Times(tally.PassedOut)}"
        : tally.Died > 0 ? $"Died {Times(tally.Died)}"
        : "Never passed out";

    private static string Times(int count) => count == 1 ? "once" : $"{count} times";

    private static string Duration(int seconds) =>
        seconds < 60 ? $"{seconds} s" : $"{(int)Math.Round(seconds / 60f)} min";

    private sealed class Tally
    {
        private readonly FallWatch falls = new();

        internal FriendState State;
        internal float Time;
        internal int BiggestFall;
        internal int PassedOut;
        internal int Died;
        internal float Carried;

        /// <returns>How far they fell, once a fall is over.</returns>
        internal float? Update(float time, ScoutMoment now)
        {
            if (now.State > State)
            {
                if (now.State == FriendState.Dead)
                {
                    Died++;
                }
                else
                {
                    PassedOut++;
                }
            }
            if (now.Carrying)
            {
                Carried += time - Time;
            }
            State = now.State;
            Time = time;

            return now.CanFall && now.State != FriendState.Dead
                ? falls.Update(time, now.Height, now.DownSpeed)
                : falls.Stop();
        }
    }
}
