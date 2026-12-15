using Content.Shared._Mriya.StationScore;
using Robust.Shared.Prototypes;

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
    /// MR. Score from which the thresholds of the active branch are counted.
    /// </summary>
    [ViewVariables]
    public float ActiveBase;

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

    [ViewVariables]
    public float PendingBase;

    /// <summary>
    /// MR. Room tasks offered so far: room type -> direction factor.
    /// </summary>
    [ViewVariables]
    public Dictionary<ProtoId<MRRoomTypePrototype>, float> RoomFactors = new();

    /// <summary>
    /// MR. Event log: milestones, rewards, chosen directions. Used for testing and the round summary.
    /// </summary>
    [ViewVariables]
    public List<MRConstructionLogEntry> Log = new();
}

/// <summary>
/// MR. Log entry; Time is the round duration at that moment.
/// </summary>
public readonly record struct MRConstructionLogEntry(TimeSpan Time, string Text);

/// <summary>
/// MR. Place on the starter map where milestone rewards appear.
/// </summary>
[RegisterComponent]
public sealed partial class MRConstructionRewardSpawnComponent : Component;
