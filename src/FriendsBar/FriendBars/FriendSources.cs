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

/// <summary>A pretend friend near you, visible only on this screen, with made-up values.</summary>
internal sealed class PretendFigure : IFriend
{
    // Far enough to have been left behind, for example after the plane crash.
    private const float MaxDistance = 30f;

    // How far away from its place a figure looks for ground or a wall.
    private const float GroundReach = 12f;
    private const float WallReach = 14f;

    private readonly int index;
    private PretendScout? scout;
    private int run = -1;
    private Vector3 ahead;

    internal PretendFigure(int index) => this.index = index;

    /// <summary>Where the player was when the scene started. Its places are measured from here.</summary>
    internal Vector3 Origin { get; private set; }

    public Vector3 Position => scout!.Center;

    public Vector3 TagPosition => scout!.AboveHead;

    public bool HasVisibleNameTag => false;

    public FriendValues Read() => PreviewStage.Scene == PreviewScene.Tour
        ? PretendFriend.At(index, Time.time, CharacterAfflictions.NumStatusTypes)
        : PretendScene.Values(
            PreviewStage.Scene, index, PreviewStage.Age, CharacterAfflictions.NumStatusTypes);

    /// <summary>Puts the figure in front of the player when a scene starts, and keeps it there.</summary>
    internal void StandNear(Character player)
    {
        if (scout == null || scout.Gone || run != PreviewStage.Run
            || Vector3.Distance(Origin, player.Center) >= MaxDistance)
        {
            run = PreviewStage.Run;
            Origin = player.Center;
            ahead = Vector3.ProjectOnPlane(player.data.lookDirection, Vector3.up).normalized;
        }
        if (scout == null || scout.Gone)
        {
            scout = PretendScout.Create(player, index);
        }

        PretendPlace place = PreviewStage.Scene == PreviewScene.Tour
            ? PretendFriend.Place(index, Time.time)
            : PretendScene.Place(PreviewStage.Scene, index, PreviewStage.Age);
        Vector3 facing = Quaternion.AngleAxis(place.Turn, Vector3.up) * ahead;
        Vector3 spot = Origin + ahead * place.Ahead + Vector3.Cross(Vector3.up, ahead) * place.Right;
        PretendPose pose = place.Pose;
        float up = place.Up;
        // A cliff to hold on to.
        if (pose == PretendPose.Climbing
            && Hits(spot + Vector3.up * up - ahead * 4f, ahead, WallReach, out RaycastHit wall)
            && Mathf.Abs(wall.normal.y) < 0.6f)
        {
            spot = wall.point;
            facing = -Vector3.ProjectOnPlane(wall.normal, Vector3.up).normalized;
        }
        else
        {
            // Nobody climbs in the air. In the tour they still do, to show the height in the list.
            if (pose == PretendPose.Climbing && PreviewStage.Scene != PreviewScene.Tour)
            {
                pose = PretendPose.Standing;
                up = 0f;
            }
            spot = Hits(spot + Vector3.up * GroundReach / 2f, Vector3.down, GroundReach * 2f, out RaycastHit ground)
                ? ground.point
                : spot + Vector3.down * 0.9f;
            spot += Vector3.up * up;
        }
        scout.Stand(pose, spot, facing);
    }

    private static bool Hits(Vector3 from, Vector3 way, float reach, out RaycastHit hit) => Physics.Raycast(
        from, way, out hit, reach, HelperFunctions.GetMask(HelperFunctions.LayerType.TerrainMap));

    internal void Remove()
    {
        if (scout is { Gone: false })
        {
            scout.Remove();
        }
        scout = null;
    }
}
