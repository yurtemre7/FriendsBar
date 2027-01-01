using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FriendsBar.FriendBars;

/// <summary>Shows who can help while you're passed out. Only reads game state.</summary>
internal sealed class HelpLineControl
{
    private readonly HelpWatch<IFriend> watch = new();
    private readonly FailureLimit failures = new();

    private HelpLineView? view;

    /// <param name="friends">Everyone except you.</param>
    /// <param name="previewFrom">Where the pretend friends come to help you, or null without Preview.</param>
    internal void Update(GUIManager gui, IReadOnlyList<IFriend> friends, Vector3? previewFrom)
    {
        if (failures.Blocks(Time.unscaledTime))
        {
            return;
        }

        // Apart from the bars, so that a failure here doesn't turn them off.
        try
        {
            (HelpLine Line, string Heading)? shown = Read(friends, previewFrom);
            if (shown is not (HelpLine line, string heading))
            {
                Remove();
                return;
            }
            // A scene change destroys the canvas and the line with it.
            if (view == null)
            {
                view = HelpLineView.Create((RectTransform)gui.dyingBarObject.transform);
            }
            view.Show(line, heading);
        }
        catch (Exception e)
        {
            failures.Add(Time.unscaledTime);
            Remove();
            Plugin.Log.LogError(
                failures.GaveUp
                    ? $"The help line is off until the game restarts: {e}"
                    : $"Couldn't show who can help, trying again soon: {e}");
        }
    }

    private (HelpLine Line, string Heading)? Read(IReadOnlyList<IFriend> friends, Vector3? previewFrom)
    {
        CharacterData data = Character.localCharacter.data;
        // The same moment at which the game shows its timer.
        if (data.fullyPassedOut && !data.dead)
        {
            string? carrier = data.carrier != null ? data.carrier.characterName ?? "" : null;
            bool turning = Character.localCharacter.refs.afflictions.willZombify;
            return Find(friends, Character.localCharacter.VirtualCenter, carrier, turning) is { } line
                ? (line, "")
                : null;
        }

        if (previewFrom is Vector3 place && !data.dead && PretendFriend.YourRescue(Time.time) is { } rescue)
        {
            return Find(
                friends.Where(friend => friend is PretendFigure), place,
                PretendFriend.YourCarrier(Time.time), turning: false) is { } line
                ? (line, $"Preview: you are passed out, {rescue.Text}")
                : null;
        }

        return null;
    }

    private HelpLine? Find(IEnumerable<IFriend> friends, Vector3 you, string? carrier, bool turning)
    {
        // Followed while carried too, so the line is right as soon as you're put down.
        HelpLine? line = watch.Update(Time.time, Metres(you), friends.Select(friend =>
        {
            FriendValues values = friend.Read();
            return (friend, values.Name, values.State == FriendState.Fine, Metres(friend.Position));
        }));
        return carrier != null ? new HelpLine(HelpKind.Carrying, carrier, TimeRuns: turning) : line;
    }

    private static System.Numerics.Vector3 Metres(Vector3 position)
    {
        Vector3 metres = position * CharacterStats.unitsToMeters;
        return new System.Numerics.Vector3(metres.x, metres.y, metres.z);
    }

    internal void Remove()
    {
        watch.Clear();
        if (view != null)
        {
            Object.Destroy(view.gameObject);
        }
        view = null;
    }
}
