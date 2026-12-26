using Content.Server._Mriya.Rts.Systems;
using Content.Server.NPC;
using Content.Server.NPC.HTN.Preconditions;
using Content.Shared._Mriya.Rts.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.Rts.NPC.Preconditions;

/// <summary>
/// Checks whether the NPC's blackboard currently contains the specified active RTS order.
/// </summary>
public sealed partial class RtsHasOrderPrecondition : HTNPrecondition
{
    [Dependency] private IEntityManager _entManager = default!;

    /// <summary>
    /// Command prototype ID to match against the blackboard's active order.
    /// </summary>
    [DataField(required: true)]
    public ProtoId<RtsCommandPrototype> Order;

    public override bool IsMet(NPCBlackboard blackboard)
    {
        if (!blackboard.TryGetValue<string>(ServerRtsHtnBridgeSystem.ActiveOrderKey, out var activeOrder, _entManager))
            return false;

        return activeOrder == Order.Id;
    }
}
