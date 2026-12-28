using System.Collections.Generic;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>The game's list of who joined or left. Messages added here appear only on this screen.</summary>
internal static class MessageLog
{
    internal static void Add(IEnumerable<string> messages)
    {
        PlayerConnectionLog? log = null;
        foreach (string message in messages)
        {
            if (log == null)
            {
                log = Object.FindAnyObjectByType<PlayerConnectionLog>();
                if (log == null)
                {
                    return;
                }
            }
            log.AddMessage($"{log.GetColorTag(log.leftColor)}{message}</color>");
        }
    }
}
