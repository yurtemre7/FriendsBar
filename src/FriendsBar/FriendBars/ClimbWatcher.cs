using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>
/// Tells about big falls and gives out the awards after a climb. Only reads game state.
/// </summary>
internal sealed class ClimbWatcher : MonoBehaviour
{
    private readonly ClimbLog<object> log = new();
    private readonly FailureLimit failures = new();
    private readonly AwardsView awards = new();

    private FriendBarsConfig config = null!;
    private Character? me;

    internal static void AddTo(GameObject host, FriendBarsConfig config) =>
        host.AddComponent<ClimbWatcher>().config = config;

    // After the game has moved characters.
    private void LateUpdate()
    {
        if (failures.Blocks(Time.unscaledTime))
        {
            return;
        }

        try
        {
            Watch();
        }
        catch (Exception e)
        {
            failures.Add(Time.unscaledTime);
            awards.ClosePreview();
            Plugin.Log.LogError(
                failures.GaveUp
                    ? $"Fall callouts and awards are off until the game restarts: {e}"
                    : $"Couldn't watch the climb, trying again soon: {e}");
        }
    }

    private void Watch()
    {
        // Every climb, and the airport before it, has new characters.
        if (me != Character.localCharacter)
        {
            me = Character.localCharacter;
            log.Clear();
        }
        GUIManager gui = GUIManager.instance;
        if (me == null || gui == null)
        {
            return;
        }

        // Winning starts a cutscene that moves everyone.
        if (me.refs.stats.CanRecord)
        {
            List<(object, string Name, int Metres)> falls = log.Update(Time.time, Scouts());
            if (config.FallCallouts.Value)
            {
                MessageLog.Add(falls.Select(fall => $"{BarRules.WithoutTags(fall.Name)} fell {fall.Metres} m"));
            }
        }
        awards.Update(gui, config, log);
    }

    private IEnumerable<(object, ScoutMoment)> Scouts()
    {
        List<Character> characters = PlayerHandler.GetAllPlayerCharacters()
            .Where(character => character != null && character._refsInitialized).ToList();
        foreach (Character character in characters)
        {
            CharacterData data = character.data;
            bool holdsOn = data.isClimbingAnything || data.currentClimbHandle != null;
            yield return (character, new ScoutMoment(
                character.IsLocal ? "You" : character.characterName ?? "",
                BarRules.StateOf(data.dead, data.passedOut || data.fullyPassedOut),
                character.Center.y * CharacterStats.unitsToMeters,
                holdsOn ? 0f : -data.avarageVelocity.y * CharacterStats.unitsToMeters,
                CanFall: !character.warping && data.carrier == null,
                Carrying: characters.Any(other => other.data.carrier == character)));
        }

        for (int index = 0; config.Preview.Value && index < PretendFriend.Count; index++)
        {
            FriendValues values = PretendFriend.At(index, Time.time, CharacterAfflictions.NumStatusTypes);
            yield return (index, new ScoutMoment(
                values.Name, values.State,
                PretendFriend.ClimbedHeight(index, Time.time) * CharacterStats.unitsToMeters,
                PretendFriend.FallSpeed(index, Time.time) * CharacterStats.unitsToMeters,
                CanFall: true, Carrying: false));
        }
    }
}
