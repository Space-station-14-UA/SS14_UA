using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;

namespace Content.Server._Mriya.Rts.HTN.Operators;

public sealed partial class RtsReleasePullOperator : HTNOperator
{
    [Dependency] private IEntityManager _ent = default!;
    private PullingSystem _pulling = default!;

    public override void Initialize(IDependencyCollection deps)
    {
        base.Initialize(deps);
        _pulling = deps.Resolve<IEntitySystemManager>().GetEntitySystem<PullingSystem>();
    }

    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (_ent.TryGetComponent<PullerComponent>(owner, out var puller) &&
            puller.Pulling is { } pulled &&
            _ent.TryGetComponent<PullableComponent>(pulled, out var pullable))
        {
            _pulling.TryStopPull(pulled, pullable, user: owner);
        }

        return HTNOperatorStatus.Finished;
    }
}
