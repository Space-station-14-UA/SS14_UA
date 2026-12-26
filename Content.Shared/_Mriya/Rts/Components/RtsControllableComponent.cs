using Content.Shared._Mriya.Rts.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.Rts.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class RtsControllableComponent : Component
{
    /// <summary>
    /// Faction this unit belongs to.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public string Faction = string.Empty;

    /// <summary>
    /// List of commands supported by this unit.
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<ProtoId<RtsCommandPrototype>> AllowedCommands = new();

    /// <summary>
    /// Selection radius used for click detection and overlay rendering.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float SelectionRadius = 0.45f;

    [DataField]
    public ProtoId<RtsCommandPrototype> DefaultOrder = "Idle";
}
