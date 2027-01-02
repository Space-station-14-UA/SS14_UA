using Content.Shared._Mriya.StationScore;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Milestones, rewards and the direction tree of a station in the "Great Construction" mode.
/// Put on the station together with <see cref="MRStationScoreComponent"/>.
/// </summary>
[RegisterComponent, Access(typeof(MRConstructionProgressSystem))]
public sealed partial class MRConstructionProgressComponent : Component
{
    [DataField(required: true)]
    public ProtoId<MRConstructionProgressionPrototype> Progression;

    /// <summary>
    /// MR. Indices of base milestones whose reward was already given. Never removed,
    /// even if the score drops later.
    /// </summary>
    [ViewVariables]
    public HashSet<int> Reached = new();

    /// <summary>
    /// MR. All chosen directions and sub-directions, in order.
    /// </summary>
    [ViewVariables]
    public List<ProtoId<MRConstructionDirectionPrototype>> Chosen = new();

    /// <summary>
    /// MR. Branch whose milestones are tracked now. Null while a choice is pending or all is done.
    /// </summary>
    [ViewVariables]
    public ProtoId<MRConstructionDirectionPrototype>? Active;

    /// <summary>
    /// MR. Indices of milestones of the active branch whose reward was already given.
    /// </summary>
    [ViewVariables]
    public HashSet<int> ActiveReached = new();

    /// <summary>
    /// MR. Directions the crew can choose from right now. Empty if no choice is pending.
    /// </summary>
    [ViewVariables]
    public List<ProtoId<MRConstructionDirectionPrototype>> PendingChoices = new();

    /// <summary>
    /// MR. Help at round start: the intro announcement and the reminder if no milestone was reached.
    /// </summary>
    [ViewVariables]
    public TimeSpan? IntroAt;

    [ViewVariables]
    public TimeSpan? ReminderAt;

    /// <summary>
    /// MR. Check below zero (DESIGN.md 4.2): since when the score is below zero without a break,
    /// when the inspection comes after the warning, and whether it has come in this negative period.
    /// </summary>
    [ViewVariables]
    public TimeSpan? NegativeSince;

    [ViewVariables]
    public TimeSpan? InspectionDue;

    [ViewVariables]
    public bool InspectionCame;

    /// <summary>
    /// MR. Room tasks offered so far: room type -> direction factor.
    /// </summary>
    [ViewVariables]
    public Dictionary<ProtoId<MRRoomTypePrototype>, float> RoomFactors = new();

    /// <summary>
    /// MR. Room complexes offered so far.
    /// </summary>
    [ViewVariables]
    public HashSet<ProtoId<MRRoomComplexPrototype>> Complexes = new();

    /// <summary>
    /// MR. Event log: milestones, rewards, chosen directions. Used for testing and the round summary.
    /// </summary>
    [ViewVariables]
    public List<MRConstructionLogEntry> Log = new();

    /// <summary>
    /// MR. Score saved every snapshot interval, for the round summary.
    /// </summary>
    [ViewVariables]
    public List<MRScoreSnapshot> Snapshots = new();

    [ViewVariables]
    public TimeSpan NextSnapshot;

    /// <summary>
    /// MR. Rewards of reached milestones that command has not taken on the terminal yet.
    /// The milestone itself is already marked as reached, so nothing is lost if the score drops.
    /// </summary>
    [ViewVariables]
    public List<MRPendingReward> PendingRewards = new();

    /// <summary>
    /// MR. Milestones (and mixes) whose reward command has not picked yet, oldest first.
    /// </summary>
    [ViewVariables]
    public List<MRPendingOffer> PendingOffers = new();

    /// <summary>
    /// MR. Rewards already given this round: never offered or given again.
    /// </summary>
    [ViewVariables]
    public HashSet<ProtoId<MRConstructionRewardPrototype>> Taken = new();

    /// <summary>
    /// MR. Rewards in the order they were taken: their hint tasks are shown in this order.
    /// </summary>
    [ViewVariables]
    public List<ProtoId<MRConstructionRewardPrototype>> TakenOrder = new();

    /// <summary>
    /// MR. Hint tasks of taken rewards and chosen directions that are done: they are not shown again.
    /// </summary>
    [ViewVariables]
    public HashSet<string> HintsDone = new();

    /// <summary>
    /// MR. Things counted by an item condition when its reward was chosen (task key and condition number).
    /// </summary>
    [ViewVariables]
    public Dictionary<string, int> HintBaselines = new();

    /// <summary>
    /// MR. Directions closed by a final fork (the agrarian path not chosen).
    /// </summary>
    [ViewVariables]
    public HashSet<ProtoId<MRConstructionDirectionPrototype>> Closed = new();

    /// <summary>
    /// MR. The pending fork is final: the directions not chosen get closed.
    /// </summary>
    [ViewVariables]
    public bool PendingExclusive;

    /// <summary>
    /// MR. Last finished branch and the threshold of its last milestone: mixing counts from there.
    /// </summary>
    [ViewVariables]
    public ProtoId<MRConstructionDirectionPrototype>? FinishedBranch;

    [ViewVariables]
    public float FinishedAt;

    /// <summary>
    /// MR. How many mix steps were reached (each fires once per round). Mixing stops when the pool is empty.
    /// </summary>
    [ViewVariables]
    public int MixReached;

    [ViewVariables]
    public bool MixDone;

    /// <summary>
    /// MR. Everything command chose, for the history window of the terminal.
    /// </summary>
    [ViewVariables]
    public List<MRChoiceRecord> History = new();
}

/// <summary>
/// MR. Rewards offered at a milestone (or by mixing) that wait for command to pick one.
/// Rewards taken meanwhile somewhere else are left out when shown.
/// </summary>
public sealed class MRPendingOffer(float threshold, List<ProtoId<MRConstructionRewardPrototype>> rewards, bool mix, LocId? name = null)
{
    public readonly float Threshold = threshold;
    public readonly List<ProtoId<MRConstructionRewardPrototype>> Rewards = rewards;
    public readonly bool Mix = mix;

    /// <summary>
    /// MR. Name of the milestone, for the terminal.
    /// </summary>
    public readonly LocId? Name = name;
}

/// <summary>
/// MR. One choice of command. Kind is a localization id ("direction", "sub-direction", "reward").
/// </summary>
public readonly record struct MRChoiceRecord(
    TimeSpan Time,
    string Kind,
    string Name,
    Color Color,
    SpriteSpecifier? Icon,
    string Who,
    float Threshold);

/// <summary>
/// MR. Reward waiting to be taken on the terminal.
/// </summary>
public sealed class MRPendingReward(float threshold, int money, List<EntProtoId> spawns)
{
    public readonly float Threshold = threshold;
    public readonly int Money = money;
    public readonly List<EntProtoId> Spawns = spawns;
}

/// <summary>
/// MR. Station score at a moment of the round (Time is the round duration).
/// </summary>
public readonly record struct MRScoreSnapshot(TimeSpan Time, float Score);

/// <summary>
/// MR. Log entry; Time is the round duration at that moment.
/// </summary>
public readonly record struct MRConstructionLogEntry(TimeSpan Time, string Text);

/// <summary>
/// MR. Place on the starter map where milestone rewards appear.
/// </summary>
[RegisterComponent]
public sealed partial class MRConstructionRewardSpawnComponent : Component;
