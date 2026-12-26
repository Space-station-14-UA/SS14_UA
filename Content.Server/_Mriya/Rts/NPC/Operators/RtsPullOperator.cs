using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;

namespace Content.Server._Mriya.Rts.HTN.Operators;

public sealed partial class RtsPullOperator : HTNOperator
{
    [Dependency] private readonly IEntityManager _ent = default!;
    private PullingSystem _pulling = default!;

    [DataField("targetKey", required: true)]
    public string TargetKey = default!;

    public override void Initialize(IDependencyCollection deps)
    {
        base.Initialize(deps);
        _pulling = deps.Resolve<IEntitySystemManager>().GetEntitySystem<PullingSystem>();
    }

    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (!blackboard.TryGetValue<EntityUid>(TargetKey, out var target, _ent))
            return HTNOperatorStatus.Failed;

        if (!_ent.TryGetComponent<PullerComponent>(owner, out var puller) ||
            !_ent.TryGetComponent<PullableComponent>(target, out var pullable))
        {
            return HTNOperatorStatus.Failed;
        }

        // Якщо вже тягнемо цю саму сутність — завдання виконано
        if (puller.Pulling == target)
            return HTNOperatorStatus.Finished;

        // Якщо тягнемо щось інше — спочатку відпускаємо
        if (puller.Pulling != null &&
            _ent.TryGetComponent<PullableComponent>(puller.Pulling.Value, out var oldPullable))
        {
            _pulling.TryStopPull(puller.Pulling.Value, oldPullable, user: owner);
        }

        return _pulling.TryStartPull(owner, target, puller, pullable)
            ? HTNOperatorStatus.Finished
            : HTNOperatorStatus.Failed;
    }
}
