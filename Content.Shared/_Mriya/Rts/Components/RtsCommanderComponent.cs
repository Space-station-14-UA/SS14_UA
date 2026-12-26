using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.Rts.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class RtsCommanderComponent : Component
{
    /// <summary>
    /// Faction whose units this commander is allowed to control.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public string Faction = string.Empty;

    /// <summary>
    /// Whether the tactical RTS mode is currently active.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsActive;

    /// <summary>
    /// Currently selected units.
    /// </summary>
    [DataField, AutoNetworkedField]
    public HashSet<NetEntity> SelectedEntities = new();

    /// <summary>
    /// Maximum distance at which this commander can see units and issue orders without external visibility providers.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float VisionRange = 20f;

    /// <summary>
    /// Action prototype granted to the commander to toggle RTS mode.
    /// </summary>
    [DataField]
    public EntProtoId ToggleAction = "ActionRtsToggleMode";

    /// <summary>
    /// Entity holding the spawned toggle action.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? ToggleActionEntity;
}
