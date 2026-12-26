using Content.Shared._Mriya.Rts.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Mriya.Rts.Components;

[Serializable, NetSerializable, DataDefinition]
public sealed partial class RtsOrderData
{
    [DataField]
    public ProtoId<RtsCommandPrototype> Command;

    [DataField]
    public NetEntity? TargetEntity;

    [DataField]
    public NetCoordinates? TargetCoordinates;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class RtsOrderComponent : Component
{
    /// <summary>
    /// Currently active order.
    /// </summary>
    [DataField, AutoNetworkedField]
    public RtsOrderData? CurrentOrder;

    /// <summary>
    /// Queue of pending orders (for Shift + right-click).
    /// </summary>
    [DataField, AutoNetworkedField]
    public Queue<RtsOrderData> OrderQueue = new();
}
