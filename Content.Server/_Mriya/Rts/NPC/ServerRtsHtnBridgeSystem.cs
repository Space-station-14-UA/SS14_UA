using Content.Server.NPC.Components;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Events;
using Content.Shared._Mriya.Rts.Prototypes;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.Rts.Systems;

/// <summary>
/// Synchronizes RTS orders with the server-side HTN blackboard using data-driven command prototypes.
/// </summary>
public sealed partial class ServerRtsHtnBridgeSystem : EntitySystem
{
    [Dependency] private HTNSystem _htn = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public const string ActiveOrderKey = "RtsOrder";
    public const string TargetCoordinatesKey = "RtsTargetCoordinates";
    public const string AttackTargetKey = "RtsAttackTarget";

    private const string DefaultRestingOrder = "Hold";

    private readonly Dictionary<EntityUid, RtsOrderData?> _pendingTransitions = new();

    /// <summary>
    /// Tracks the order version when the current HTN plan was last started,
    /// so a finishing RtsClearOrderOperator cannot wipe a newer order.
    /// </summary>
    private readonly Dictionary<EntityUid, int> _appliedVersion = new();
    private readonly Dictionary<EntityUid, int> _latestVersion = new();

    public override void Initialize()
    {
        base.Initialize();

        UpdatesBefore.Add(typeof(NPCSystem));
        SubscribeLocalEvent<RtsOrderComponent, RtsOrderIssuedEvent>(OnOrderIssued);
        SubscribeLocalEvent<RtsControllableComponent, ComponentStartup>(OnControllableStartup);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_pendingTransitions.Count == 0)
            return;

        foreach (var (uid, order) in _pendingTransitions)
        {
            if (Deleted(uid) || !TryComp<HTNComponent>(uid, out var htn))
                continue;

            if (htn.Plan != null)
                _htn.ShutdownPlan(htn);

            ApplyOrderToBlackboard(uid, htn, order);

            if (_latestVersion.TryGetValue(uid, out var ver))
                _appliedVersion[uid] = ver;
        }

        _pendingTransitions.Clear();
    }

    private void OnOrderIssued(Entity<RtsOrderComponent> ent, ref RtsOrderIssuedEvent args)
    {
        BumpVersion(ent.Owner);
        _pendingTransitions[ent.Owner] = args.Order;
    }

    /// <summary>
    /// Schedules a safe cancellation of active orders and sets the unit's resting HTN state.
    /// </summary>
    public void ScheduleClearOrder(EntityUid uid, string fallbackOrder = DefaultRestingOrder)
    {
        BumpVersion(uid);
        _pendingTransitions[uid] = new RtsOrderData { Command = fallbackOrder };
    }

    /// <summary>
    /// Advances the unit's order queue if no newer order transition is already pending.
    /// </summary>
    public void AdvanceOrderQueue(Entity<RtsOrderComponent> ent)
    {
        // A newer order was issued while the previous task was finishing — do not wipe it.
        if (_pendingTransitions.ContainsKey(ent.Owner))
            return;

        var latest = _latestVersion.GetValueOrDefault(ent.Owner);
        var applied = _appliedVersion.GetValueOrDefault(ent.Owner);
        if (latest != applied)
            return;

        if (ent.Comp.OrderQueue.TryDequeue(out var next))
        {
            ent.Comp.CurrentOrder = next;
            Dirty(ent);
            BumpVersion(ent.Owner);
            _pendingTransitions[ent.Owner] = next;
        }
        else
        {
            ent.Comp.CurrentOrder = null;
            Dirty(ent);
            BumpVersion(ent.Owner);
            _pendingTransitions[ent.Owner] = null;
        }
    }

    private void BumpVersion(EntityUid uid)
    {
        _latestVersion[uid] = _latestVersion.GetValueOrDefault(uid) + 1;
    }

    private void ApplyOrderToBlackboard(EntityUid uid, HTNComponent htn, RtsOrderData? order)
    {
        var bb = htn.Blackboard;
        var defaultOrder = TryComp<RtsControllableComponent>(uid, out var controllable)
            ? controllable.DefaultOrder.Id
            : DefaultRestingOrder;

        if (order is not { } current ||
            !_proto.TryIndex(current.Command, out var cmdProto) ||
            cmdProto.ClearsOrders)
        {
            var restingOrder = order?.Command.Id ?? defaultOrder;
            bb.SetValue(ActiveOrderKey, restingOrder);
            // Do NOT remove TargetCoordinatesKey or target entity keys:
            // an in-flight HTN plan can still call MoveToOperator/MeleeOperator.Startup().
            return;
        }

        var targetEntityKey = string.IsNullOrWhiteSpace(cmdProto.HtnKey)
            ? AttackTargetKey
            : cmdProto.HtnKey;

        var requiresEntity = cmdProto.TargetType == RtsTargetType.Entity;
        var requiresCoords = cmdProto.TargetType == RtsTargetType.Coordinates;

        EntityUid? targetUid = null;
        if (current.TargetEntity is { } netTarget && TryGetEntity(netTarget, out targetUid))
        {
            bb.SetValue(targetEntityKey, targetUid.Value);
        }
        else if (requiresEntity)
        {
            bb.SetValue(ActiveOrderKey, defaultOrder);
            return;
        }

        EntityCoordinates? resolvedCoords = null;
        if (current.TargetCoordinates is { } netCoords)
        {
            var coords = GetCoordinates(netCoords);
            if (coords.IsValid(EntityManager))
                resolvedCoords = coords;
        }
        else if (targetUid != null)
        {
            var coords = Transform(targetUid.Value).Coordinates;
            if (coords.IsValid(EntityManager))
                resolvedCoords = coords;
        }

        if (resolvedCoords == null)
        {
            if (requiresCoords || (cmdProto.TargetType == RtsTargetType.Both && targetUid == null))
            {
                bb.SetValue(ActiveOrderKey, defaultOrder);
                return;
            }
        }
        else
        {
            bb.SetValue(TargetCoordinatesKey, resolvedCoords.Value);
        }

        bb.SetValue(ActiveOrderKey, current.Command.Id);
    }

    private void OnControllableStartup(Entity<RtsControllableComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<HTNComponent>(ent.Owner, out var htn))
            return;

        if (!htn.Blackboard.ContainsKey(ActiveOrderKey))
            htn.Blackboard.SetValue(ActiveOrderKey, ent.Comp.DefaultOrder.Id);
    }
}
