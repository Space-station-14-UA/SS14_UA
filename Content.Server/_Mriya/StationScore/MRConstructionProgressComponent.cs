using Content.Shared._Mriya.StationScore;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Milestones, rewards and the chosen direction of a station in the "Great Construction" mode.
/// Put on the station together with <see cref="MRStationScoreComponent"/>.
/// </summary>
[RegisterComponent, Access(typeof(MRConstructionProgressSystem))]
public sealed partial class MRConstructionProgressComponent : Component
{
    [DataField(required: true)]
    public ProtoId<MRConstructionProgressionPrototype> Progression;

    /// <summary>
    /// MR. Indices of milestones whose reward was already given. Never removed,
    /// even if the score drops later.
    /// </summary>
    [ViewVariables]
    public HashSet<int> Reached = new();

    [ViewVariables]
    public ProtoId<MRConstructionDirectionPrototype>? Direction;

    /// <summary>
    /// MR. The crew reached a milestone that asks to choose a direction, and has not chosen yet.
    /// </summary>
    [ViewVariables]
    public bool ChoicePending;

    /// <summary>
    /// MR. Event log: milestones, rewards, chosen direction. Used for testing and the round summary.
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
