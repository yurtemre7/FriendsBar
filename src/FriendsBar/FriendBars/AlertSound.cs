using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>Plays the alert tone through the game's own sound player, so the game's volume settings apply.</summary>
internal sealed class AlertSound
{
    private SFX_Instance? sound;

    internal void Play()
    {
        if (SFX_Player.instance == null)
        {
            return;
        }
        if (sound == null)
        {
            sound = Create();
        }
        sound.Play();
    }

    private static SFX_Instance Create()
    {
        float[] samples = AlertTone.Samples();
        AudioClip clip = AudioClip.Create(
            "FriendsBar alert", samples.Length, channels: 1, AlertTone.SampleRate, stream: false);
        clip.hideFlags = HideFlags.HideAndDontSave;
        clip.SetData(samples, 0);

        SFX_Instance created = ScriptableObject.CreateInstance<SFX_Instance>();
        created.hideFlags = HideFlags.HideAndDontSave;
        created.clips = [clip];
        created.settings = new SFX_Settings
        {
            volume = 0.5f,
            volume_Variation = 0f,
            pitch_Variation = 0f,
            // Equally loud wherever the camera is.
            spatialBlend = 0f,
            dopplerLevel = 0f,
        };
        return created;
    }
}
