using System;

namespace FriendsBar.FriendBars;

/// <summary>A short sound of two falling notes, worked out instead of stored in a file.</summary>
public static class AlertTone
{
    public const int SampleRate = 44100;

    private const float NoteLength = 0.13f;
    private const float FadeIn = 0.005f;
    private static readonly float[] Notes = [587.3f, 440f];

    public static float[] Samples()
    {
        int perNote = (int)(NoteLength * SampleRate);
        var samples = new float[perNote * Notes.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)(i % perNote) / SampleRate;
            // Each note starts and ends silent, so it doesn't click.
            float loudness = Math.Min(1f, time / FadeIn) * (float)Math.Pow(1f - time / NoteLength, 1.5);
            double angle = 2.0 * Math.PI * Notes[i / perNote] * time;
            samples[i] = loudness * (float)(0.75 * Math.Sin(angle) + 0.25 * Math.Sin(2.0 * angle));
        }
        return samples;
    }
}
