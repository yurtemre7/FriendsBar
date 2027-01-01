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
            Rescue: state == FriendState.PassedOut ? ReadRescue() : null,
            CarriedBy: data.carrier != null && !data.carrier.IsLocal ? data.carrier.characterName : null,
            CanPassOut: !data.isSkeleton);
    }

    /// <summary>
    /// Every player's game runs this timer for every friend. It can't see a friend holding the button to
    /// give up, so they may die sooner.
    /// </summary>
    private Rescue ReadRescue()
    {
        bool mayWakeAlone = Character.HasMeaningfulTempStatuses();
        return Rescue.From(
            Character.data.deathTimer,
            nobodyLeftToHelp: !mayWakeAlone && Character.NobodyIsAlive(),
            carried: Character.data.carrier != null,
            turning: Character.refs.afflictions.willZombify,
            // Only set when the friend passes out while we're in the lobby. The timer isn't sent to people
            // who join later, so it starts from the beginning for them.
            atMost: Character.data.lastPassedOut <= 0f,
            mayWakeAlone);
    }
}

/// <summary>A plain capsule standing near you, visible only on this screen, with made-up values.</summary>
internal sealed class PretendFigure : IFriend
{
    // Far enough to have been left behind, for example after the plane crash.
    private const float MaxDistance = 30f;

    private readonly int index;
    private GameObject? body;
    private Vector3 ahead;

    internal PretendFigure(int index) => this.index = index;

    /// <summary>Where the player was when the figure appeared. Its places are measured from here.</summary>
    internal Vector3 Origin { get; private set; }

    public Vector3 Position => body!.transform.position;

    public Vector3 TagPosition => body!.transform.position + Vector3.up * 1.5f;

    public bool HasVisibleNameTag => false;

    public FriendValues Read() =>
        PretendFriend.At(index, Time.time, CharacterAfflictions.NumStatusTypes);

    /// <summary>Puts the figure in front of the player, unless it's already nearby.</summary>
    internal void StandNear(Character player)
    {
        if (body == null || Vector3.Distance(Origin, player.Center) >= MaxDistance)
        {
            Origin = player.Center;
            ahead = Vector3.ProjectOnPlane(player.data.lookDirection, Vector3.up).normalized;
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

        (float forward, float right, float up) = PretendFriend.Place(index, Time.time);
        body.transform.position =
            Origin + ahead * forward + Vector3.Cross(Vector3.up, ahead) * right + Vector3.up * up;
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
