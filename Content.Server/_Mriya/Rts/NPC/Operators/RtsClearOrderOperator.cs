using Content.Server._Mriya.Rts.Systems;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;
using Content.Shared._Mriya.Rts.Components;

namespace Content.Server._Mriya.Rts.HTN;

/// <summary>
/// Completes the current RTS order and immediately advances to the next queued order
/// without triggering a redundant ShutdownPlan cycle.
/// </summary>
public sealed partial class RtsClearOrderOperator : HTNOperator
{
    [Dependency] private IEntityManager _entManager = default!;

    [DataField("targetKey")]
    public string? TargetKey;

    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);

        if (!_entManager.TryGetComponent<RtsOrderComponent>(owner, out var orderComp))
            return HTNOperatorStatus.Finished;

        var bridge = _entManager.System<ServerRtsHtnBridgeSystem>();
        bridge.AdvanceOrderQueue((owner, orderComp));

        return HTNOperatorStatus.Finished;
    }
}
