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

    /// <summary>
    /// MR. After the last milestone of a branch: every this many points (counted from that milestone)
    /// a reward of the branch that was not taken yet is mixed in. 0 turns mixing off.
    /// </summary>
    [DataField]
    public float MixStep = 1000f;

    /// <summary>
    /// MR. Choice: command picks one of <see cref="MixChoices"/> random rewards. Direct: one random reward comes at once.
    /// </summary>
    [DataField]
    public MRMixMode MixMode = MRMixMode.Choice;

    [DataField]
    public int MixChoices = 3;

    /// <summary>
    /// MR. Station announcement at round start: what the mode is, the first goal, where the terminal is.
    /// </summary>
    [DataField]
    public LocId? IntroAnnouncement;

    [DataField]
    public TimeSpan IntroDelay = TimeSpan.FromSeconds(20);

    /// <summary>
    /// MR. Reminder if no milestone was reached by then.
    /// </summary>
    [DataField]
    public LocId? ReminderAnnouncement;

    [DataField]
    public TimeSpan ReminderDelay = TimeSpan.FromMinutes(5);

    /// <summary>
    /// MR. Check when the score is below zero (DESIGN.md 4.2). Off: nothing happens below zero.
    /// </summary>
    [DataField]
    public bool NegativeCheck;

    /// <summary>
    /// MR. How long the score must stay below zero (without a break) before the warning announcement.
    /// </summary>
    [DataField]
    public TimeSpan NegativeWarningDelay = TimeSpan.FromMinutes(10);

    /// <summary>
    /// MR. Time after the warning to restore the station; then the inspection comes and admins are notified.
    /// </summary>
    [DataField]
    public TimeSpan NegativeInspectionDelay = TimeSpan.FromMinutes(30);
}

public enum MRMixMode : byte
{
    Choice,
    Direct,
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
    /// MR. Short name of the milestone ("Наведіть лад"). Without it the terminal says "milestone N".
    /// </summary>
    [DataField]
    public LocId? Name;

    /// <summary>
    /// MR. Hint tasks shown while this milestone is the next goal (DESIGN.md 5.3).
    /// Without them, a branch milestone shows "build the room" for each offered reward with a room type.
    /// </summary>
    [DataField]
    public List<MRHintTask> Tasks = new();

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
    /// MR. Final fork: the directions not chosen are closed for the whole round
    /// (their milestones, rewards and mixing are never offered).
    /// </summary>
    [DataField]
    public bool ExclusiveChoice = true;

    /// <summary>
    /// MR. Rewards offered here; command picks exactly one on the terminal. Rewards already taken
    /// (or whose <see cref="MRConstructionRewardPrototype.Requires"/> are not taken) are left out,
    /// so a reward not picked comes back wherever it is listed again.
    /// </summary>
    [DataField]
    public List<ProtoId<MRConstructionRewardPrototype>> Offer = new();
}

/// <summary>
/// MR. A reward that can be offered at milestones (one of several cards on the terminal).
/// The same reward can be listed at several milestones; it is given only once per round.
/// </summary>
[Prototype("mrConstructionReward")]
public sealed partial class MRConstructionRewardPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Description;

    [DataField]
    public Color Color = Color.Gold;

    [DataField]
    public SpriteSpecifier? Icon;

    /// <summary>
    /// MR. Money added to the station cargo account when taken.
    /// </summary>
    [DataField]
    public int Money;

    /// <summary>
    /// MR. Entities spawned at the reward point when taken. Repeat an id to spawn it several times.
    /// </summary>
    [DataField]
    public List<EntProtoId> Spawns = new();

    /// <summary>
    /// MR. Room tasks (bonus multipliers) that come with this reward. Not a requirement to build the room.
    /// </summary>
    [DataField]
    public List<MRRoomOffer> Rooms = new();

    /// <summary>
    /// MR. Offered only after all of these were taken (the second room of a big branch needs the first).
    /// </summary>
    [DataField]
    public List<ProtoId<MRConstructionRewardPrototype>> Requires = new();

    /// <summary>
    /// MR. Room type of the room this reward is for: the hint task "build the room" checks it.
    /// Without it the task is shown as advice.
    /// </summary>
    [DataField]
    public ProtoId<MRRoomTypePrototype>? RoomType;

    /// <summary>
    /// MR. Hint tasks this reward adds once taken. They stay on the terminal until done.
    /// Empty: "build the room" by <see cref="RoomType"/>, or no task without a room type.
    /// </summary>
    [DataField]
    public List<MRHintTask> Tasks = new();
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
    /// MR. Hint tasks the direction adds once chosen. They stay on the terminal until done.
    /// </summary>
    [DataField]
    public List<MRHintTask> Tasks = new();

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

    /// <summary>
    /// MR. Passive score bonuses that work from the moment this direction is chosen.
    /// </summary>
    [DataField]
    public List<MRPassiveBonus> PassiveBonuses = new();
}
