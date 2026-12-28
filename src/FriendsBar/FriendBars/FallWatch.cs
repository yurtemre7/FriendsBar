using System;
using System.Collections.Generic;
using System.Linq;

namespace FriendsBar.FriendBars;

/// <summary>Measures one scout's falls from where they are and how quickly they come down.</summary>
public sealed class FallWatch
{
    // In the game's metres per second. Climbing and floating down are slower.
    private const float FallingSpeed = 8f;

    // Bouncing off a ledge doesn't end a fall.
    private const float LongestPause = 0.5f;

    // A fall starts slowly, so its top is a moment before it's fast enough to notice.
    private const float LookBack = 1f;

    // Nobody moves this far between two frames, unless the game puts them somewhere else.
    private const float LongestStep = 30f;

    private readonly Queue<(float Time, float Height)> recent = new();

    private float last;
    private float top;
    private float bottom;
    private float lastFast;
    private bool falling;

    /// <returns>How far they fell, once a fall is over.</returns>
    public float? Update(float time, float height, float downSpeed)
    {
        float? ended = null;
        if (recent.Count > 0 && Math.Abs(height - last) > LongestStep)
        {
            ended = Stop();
        }

        last = height;
        recent.Enqueue((time, height));
        while (recent.Peek().Time < time - LookBack)
        {
            recent.Dequeue();
        }

        if (downSpeed >= FallingSpeed)
        {
            if (!falling)
            {
                falling = true;
                top = recent.Max(moment => moment.Height);
                bottom = height;
            }
            lastFast = time;
        }

        if (falling)
        {
            bottom = Math.Min(bottom, height);
            if (time - lastFast > LongestPause)
            {
                ended = Stop();
            }
        }
        return ended;
    }

    /// <summary>Forgets where they were, because something else moves them now.</summary>
    /// <returns>How far they had fallen, if they were falling.</returns>
    public float? Stop()
    {
        recent.Clear();
        if (!falling)
        {
            return null;
        }
        falling = false;
        return top - bottom;
    }
}
