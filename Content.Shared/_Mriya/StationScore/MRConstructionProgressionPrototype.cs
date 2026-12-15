using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. Milestones of the "Great Construction" mode: score thresholds, one-time rewards
/// and the point where the crew chooses the station direction.
/// </summary>
[Prototype("mrConstructionProgression")]
public sealed partial class MRConstructionProgressionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// MR. Milestones in increasing order of their thresholds.
    /// </summary>
    [DataField(required: true)]
    public List<MRConstructionMilestone> Milestones = new();

    /// <summary>
    /// MR. Directions the crew can choose from.
    /// </summary>
    [DataField]
    public List<ProtoId<MRConstructionDirectionPrototype>> Directions = new();
}

[DataDefinition]
public sealed partial class MRConstructionMilestone
{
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
    /// MR. If true and no direction is chosen yet, the crew is asked to choose one.
    /// </summary>
    [DataField]
    public bool ChooseDirection;
}

/// <summary>
/// MR. Station direction: entertainment, engineering, agrarian...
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
}
