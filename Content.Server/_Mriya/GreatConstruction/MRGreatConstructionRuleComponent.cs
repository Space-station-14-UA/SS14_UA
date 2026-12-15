using Content.Shared.Maps;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.GreatConstruction;

/// <summary>
/// MR. Game rule for the "Great Construction" mode: players build up a small starter station.
/// The round does not end on its own; command ends it through the usual evacuation call.
/// </summary>
[RegisterComponent, Access(typeof(MRGreatConstructionRuleSystem))]
public sealed partial class MRGreatConstructionRuleComponent : Component
{
    /// <summary>
    /// MR. Value of shuttle.auto_call_time before the rule disabled it, restored when the rule ends.
    /// Null if the rule has not changed the CVar.
    /// </summary>
    [ViewVariables]
    public int? PreviousAutoCallTime;

    /// <summary>
    /// MR. Station map that is always loaded for this mode, replacing whatever map was selected
    /// (vote, rotation, game.map CVar).
    /// </summary>
    [DataField(required: true)]
    public ProtoId<GameMapPrototype> Map;
}
