using BepInEx;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>Which scene Preview shows, and the keys that change it.</summary>
internal static class PreviewStage
{
    internal static PreviewScene Scene { get; private set; } = PreviewScene.Tour;

    /// <summary>In seconds since the scene started.</summary>
    internal static float Age => Time.time - since;

    /// <summary>Different each time a scene starts, even if it's the same one again.</summary>
    internal static int Run { get; private set; }

    internal static int Friends => Scene == PreviewScene.Tour ? PretendFriend.Count : PretendScene.Friends;

    internal static bool HasPings => Scene is PreviewScene.Tour or PreviewScene.Ping;

    internal static Rescue? YourRescue => Scene == PreviewScene.Tour
        ? PretendFriend.YourRescue(Time.time)
        : PretendScene.YourRescue(Scene);

    internal static string? YourCarrier => Scene == PreviewScene.Tour
        ? PretendFriend.YourCarrier(Time.time)
        : PretendScene.YourCarrier(Scene);

    private static float since;

    internal static void ReadKeys(FriendBarsConfig config)
    {
        if (UnityInput.Current.GetKeyDown(config.NextSceneKey.Value))
        {
            StartNamed(PretendScene.Next(Scene));
            return;
        }

        for (int number = 0; number < PretendScene.Count; number++)
        {
            if (UnityInput.Current.GetKeyDown(KeyCode.Keypad0 + number))
            {
                StartNamed((PreviewScene)number);
                return;
            }
        }
    }

    internal static void Start(PreviewScene scene)
    {
        Scene = scene;
        since = Time.time;
        Run++;
    }

    private static void StartNamed(PreviewScene scene)
    {
        Start(scene);
        MessageLog.Add([$"Preview {(int)scene}: {PretendScene.Title(scene)}"]);
    }
}
