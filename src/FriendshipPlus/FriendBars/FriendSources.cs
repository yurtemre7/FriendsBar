using System.Linq;
using UnityEngine;

namespace FriendshipPlus.FriendBars;

/// <summary>Someone who can have a bar: a real player or a pretend one.</summary>
internal interface IFriend
{
    /// <summary>Your own head is behind the camera, so there's nowhere to put a bar.</summary>
    bool HasOverheadBar { get; }

    Vector3 TagPosition { get; }

    /// <summary>Up close the game already shows the name, so the bar doesn't repeat it.</summary>
    bool HasVisibleNameTag { get; }

    FriendValues Read();
}

/// <summary>Equal when they wrap the same character, so bars can be looked up by friend.</summary>
internal sealed record RealFriend(Character Character) : IFriend
{
    public bool HasOverheadBar => !Character.IsLocal;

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
        return new FriendValues(
            BarRules.DisplayName(Character.characterName, Character.photonView.Owner?.NickName),
            BarRules.StateOf(data.dead, data.passedOut || data.fullyPassedOut),
            data.currentStamina,
            Character.GetMaxStamina(),
            data.extraStamina,
            data.petrifyAmount / 100f,
            afflictions.currentStatuses,
            Shielded: data.isInvincible,
            SafeFromHunger: !afflictions.canGetHungry);
    }
}

/// <summary>A plain capsule standing near you, visible only on this screen, with made-up values.</summary>
internal sealed class PretendFigure : IFriend
{
    // Far enough to have been left behind, for example after the plane crash.
    private const float MaxDistance = 40f;

    private readonly int index;
    private GameObject? body;

    internal PretendFigure(int index) => this.index = index;

    public bool HasOverheadBar => true;

    public Vector3 TagPosition => body!.transform.position + Vector3.up * 1.5f;

    public bool HasVisibleNameTag => false;

    public FriendValues Read() =>
        PretendFriend.At(index, Time.time, CharacterAfflictions.NumStatusTypes);

    /// <summary>Puts the figure in front of the player, unless it's already nearby.</summary>
    internal void StandNear(Character player)
    {
        if (body == null)
        {
            body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "FriendshipPlus pretend friend";
            // Nothing can touch it, so it can't affect the game.
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial =
                player.refs.customization.refs.mainRenderer.sharedMaterial;
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
        }
        else if (Vector3.Distance(body.transform.position, player.Center) < MaxDistance)
        {
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(player.data.lookDirection, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        body.transform.position = player.Center + forward * (5f + index * 4f) + right * (index == 0 ? -1.5f : 2f);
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
