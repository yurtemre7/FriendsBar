using System.Linq;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>Someone who can have a bar: a real player or a pretend one.</summary>
internal interface IFriend
{
    /// <summary>Where they are, or were last alive.</summary>
    Vector3 Position { get; }

    Vector3 TagPosition { get; }

    /// <summary>Up close the game already shows the name, so the bar doesn't repeat it.</summary>
    bool HasVisibleNameTag { get; }

    FriendValues Read();
}

/// <summary>Equal when they wrap the same character, so bars can be looked up by friend.</summary>
internal sealed record RealFriend(Character Character) : IFriend
{
    public Vector3 Position => Character.VirtualCenter;

    public Vector3 TagPosition
    {
        get
        {
            IsLookedAt tag = Character.GetComponentInChildren<IsLookedAt>(includeInactive: true);
            return tag != null && tag.playerNamePos != null
                ? tag.playerNamePos.position
                : Character.Head + Vector3.up;
        }
    }

    public bool HasVisibleNameTag =>
        GUIManager.instance.playerNames.playerNameText.Any(tag =>
            tag != null
            && tag.gameObject.activeSelf
            && tag.characterInteractable != null
            && tag.characterInteractable.character == Character);

    public FriendValues Read()
    {
        CharacterData data = Character.data;
        CharacterAfflictions afflictions = Character.refs.afflictions;
        FriendState state = BarRules.StateOf(data.dead, data.passedOut || data.fullyPassedOut);
        return new FriendValues(
            // Not set yet while someone is joining.
            Character.characterName ?? "",
            state,
            data.currentStamina,
            Character.GetMaxStamina(),
            data.extraStamina,
            data.petrifyAmount / 100f,
            afflictions.currentStatuses,
            Shielded: data.isInvincible,
            SafeFromHunger: !afflictions.canGetHungry,
            Rescue: state == FriendState.PassedOut ? ReadRescue() : null);
    }

    /// <summary>
    /// Every player's game runs this timer for every friend. It can't see a friend holding the button to
    /// give up, so they may die sooner.
    /// </summary>
    private Rescue ReadRescue() =>
        Rescue.From(
            Character.data.deathTimer,
            nobodyLeftToHelp: !Character.HasMeaningfulTempStatuses() && Character.NobodyIsAlive(),
            carried: Character.data.carrier != null,
            turning: Character.refs.afflictions.willZombify);
}

/// <summary>A plain capsule standing near you, visible only on this screen, with made-up values.</summary>
internal sealed class PretendFigure : IFriend
{
    // Far enough to have been left behind, for example after the plane crash.
    private const float MaxDistance = 40f;

    private readonly int index;
    private GameObject? body;
    private Vector3 ground;

    internal PretendFigure(int index) => this.index = index;

    public Vector3 Position => body!.transform.position;

    public Vector3 TagPosition => body!.transform.position + Vector3.up * 1.5f;

    public bool HasVisibleNameTag => false;

    public FriendValues Read() =>
        PretendFriend.At(index, Time.time, CharacterAfflictions.NumStatusTypes);

    /// <summary>Puts the figure in front of the player, unless it's already nearby.</summary>
    internal void StandNear(Character player)
    {
        if (body == null || Vector3.Distance(ground, player.Center) >= MaxDistance)
        {
            Vector3 forward = Vector3.ProjectOnPlane(player.data.lookDirection, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            ground = player.Center + forward * (5f + index * 4f) + right * (index == 0 ? -1.5f : 2f);
        }

        if (body == null)
        {
            body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "FriendsBar pretend friend";
            // Nothing can touch it, so it can't affect the game.
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial =
                player.refs.customization.refs.mainRenderer.sharedMaterial;
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
        }

        body.transform.position = ground + Vector3.up * PretendFriend.ClimbedHeight(index, Time.time);
    }

    internal void Remove()
    {
        if (body != null)
        {
            Object.Destroy(body);
            body = null;
        }
    }
}
