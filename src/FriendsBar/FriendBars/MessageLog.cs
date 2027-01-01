using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>The game's list of who joined or left. Messages added here appear only on this screen.</summary>
internal static class MessageLog
{
    private static readonly Color GoodColor = new(0.65f, 0.94f, 0.29f);
    private static readonly Color BadColor = new(1f, 0.52f, 0.32f);

    private static PlayerConnectionLog? shown;

    /// <summary>In the colour the game uses when someone leaves.</summary>
    internal static void Add(IEnumerable<string> messages) =>
        Write(messages.Select(message => (message, (Color?)null)));

    /// <summary>In colours of their own, so they don't look like someone joining or leaving.</summary>
    internal static void Add(IEnumerable<News> news) =>
        Write(news.Select(item => (item.Text, (Color?)(item.Good ? GoodColor : BadColor))));

    /// <summary>From the top of the canvas to the end of the last message, or 0 without messages.</summary>
    internal static float Depth(RectTransform canvas)
    {
        if (shown == null)
        {
            shown = Object.FindAnyObjectByType<PlayerConnectionLog>();
        }
        if (shown == null || !shown.isActiveAndEnabled || string.IsNullOrEmpty(shown.text.text))
        {
            return 0f;
        }
        Vector3 end = shown.text.transform.TransformPoint(shown.text.textBounds.min);
        return Mathf.Max(0f, canvas.rect.yMax - canvas.InverseTransformPoint(end).y);
    }

    private static void Write(IEnumerable<(string Text, Color? Color)> messages)
    {
        PlayerConnectionLog? log = null;
        foreach ((string text, Color? color) in messages)
        {
            if (log == null)
            {
                log = Object.FindAnyObjectByType<PlayerConnectionLog>();
                if (log == null)
                {
                    return;
                }
            }
            log.AddMessage($"{log.GetColorTag(color ?? log.leftColor)}{text}</color>");
        }
    }
}
