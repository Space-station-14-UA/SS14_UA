using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. Base milestones of the "Great Construction" mode: score thresholds, one-time rewards
/// and the point where the crew chooses the first station direction.
/// </summary>
[Prototype("mrConstructionProgression")]
public sealed partial class MRConstructionProgressionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// MR. Base milestones in increasing order of their thresholds. Thresholds are absolute.
    /// </summary>
    [DataField(required: true)]
    public List<MRConstructionMilestone> Milestones = new();

    /// <summary>
    /// MR. Main directions. Offered at the milestone with <see cref="MRConstructionMilestone.ChooseDirection"/>,
    /// and again (the ones not chosen yet) every time the current branch is finished.
    /// </summary>
    [DataField]
    public List<ProtoId<MRConstructionDirectionPrototype>> Directions = new();

    /// <summary>
    /// MR. Room tasks given at the start of the round (cargo storage).
    /// </summary>
    [DataField]
    public List<MRRoomOffer> StartRooms = new();

    /// <summary>
    /// MR. If true, when a branch is finished the main directions not chosen yet are offered again.
    /// Thresholds are absolute, so a later branch gets at once the milestones already passed.
    /// Off in the first version: the ladder ends with the first branch.
    /// </summary>
    [DataField]
    public bool OfferRemainingDirections;

    /// <summary>
    /// MR. How often the score is saved for the statistics of the round summary.
    /// </summary>
    [DataField]
    public TimeSpan SnapshotInterval = TimeSpan.FromMinutes(5);
}

[DataDefinition]
public sealed partial class MRConstructionMilestone
{
    /// <summary>
    /// MR. Score needed (absolute, the same ladder for base and direction milestones).
    /// </summary>
    [DataField(required: true)]
    public float Threshold;

    /// <summary>
    /// MR. Money added to the station cargo account. Given once.
    /// </summary>
    [DataField]
    public int Money;

    /// <summary>
    /// MR. Entities spawned at the reward point. Repeat an id to spawn it several times. Given once.
    /// </summary>
    [DataField]
    public List<EntProtoId> Spawns = new();

    /// <summary>
    /// MR. Base milestones only: if true, the crew is asked to choose a main direction.
    /// </summary>
    [DataField]
    public bool ChooseDirection;

    /// <summary>
    /// MR. Room tasks offered at this milestone: these room types get the direction bonus from now on.
    /// </summary>
    [DataField]
    public List<MRRoomOffer> Rooms = new();

    /// <summary>
    /// MR. Room complexes that start to count from this milestone.
    /// </summary>
    [DataField]
    public List<ProtoId<MRRoomComplexPrototype>> Complexes = new();

    /// <summary>
    /// MR. Fork: the crew chooses one of these directions (usually sub-directions) to continue with.
    /// </summary>
    [DataField]
    public List<ProtoId<MRConstructionDirectionPrototype>> Choices = new();

    /// <summary>
    /// MR. Direction milestones only: reward variants, command picks one of them on the terminal.
    /// </summary>
    [DataField]
    public List<MRMilestoneOption> Options = new();
}

/// <summary>
/// MR. One reward variant of a direction milestone, shown on the terminal as a big button.
/// </summary>
[DataDefinition]
public sealed partial class MRMilestoneOption
{
    /// <summary>
    /// MR. Unique within its milestone.
    /// </summary>
    [DataField(required: true)]
    public string Id = string.Empty;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Description;

    [DataField]
    public Color Color = Color.Gold;

    [DataField]
    public SpriteSpecifier? Icon;

    /// <summary>
    /// MR. Money added to the station cargo account when picked.
    /// </summary>
    [DataField]
    public int Money;

    /// <summary>
    /// MR. Entities spawned at the reward point when picked.
    /// </summary>
    [DataField]
    public List<EntProtoId> Spawns = new();

    /// <summary>
    /// MR. Extra room tasks of this variant.
    /// </summary>
    [DataField]
    public List<MRRoomOffer> Rooms = new();
}

/// <summary>
/// MR. A room task of a direction: the room type gets <see cref="Factor"/> on top of its own multiplier.
/// A low factor means a low priority for this direction.
/// </summary>
[DataDefinition]
public sealed partial class MRRoomOffer
{
    [DataField(required: true)]
    public ProtoId<MRRoomTypePrototype> RoomType;

    [DataField]
    public float Factor = 1.5f;
}

/// <summary>
/// MR. Station direction (entertainment, engineering...) or a sub-direction (energy, comms...).
/// A direction is a "development vector": choosing it gives an advance right away
/// and offers room tasks, then its own milestones follow, possibly with forks.
/// </summary>
[Prototype("mrConstructionDirection")]
public sealed partial class MRConstructionDirectionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Description;

    /// <summary>
    /// MR. Colour of the underline of the direction button on the terminal.
    /// </summary>
    [DataField]
    public Color Color = Color.Gold;

    /// <summary>
    /// MR. Picture on the direction button.
    /// </summary>
    [DataField]
    public SpriteSpecifier? Icon;

    /// <summary>
    /// MR. Advance given right when the direction is chosen.
    /// </summary>
    [DataField]
    public int AdvanceMoney;

    [DataField]
    public List<EntProtoId> AdvanceSpawns = new();

    /// <summary>
    /// MR. Room tasks offered right when the direction is chosen.
    /// </summary>
    [DataField]
    public List<MRRoomOffer> Rooms = new();

    /// <summary>
    /// MR. Milestones of this branch (absolute thresholds, reached in order): kits, room tasks, forks.
    /// When all are reached and the last one has no fork, the branch is finished.
    /// </summary>
    [DataField]
    public List<MRConstructionMilestone> Milestones = new();
}
