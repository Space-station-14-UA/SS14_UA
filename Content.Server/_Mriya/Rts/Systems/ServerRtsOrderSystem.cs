using Content.Server.Examine;
using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Events;
using Content.Shared._Mriya.Rts.Systems;
using Content.Shared.Internals;

namespace Content.Server._Mriya.Rts.Systems;

public sealed partial class ServerRtsOrderSystem : EntitySystem
{
    [Dependency] private RtsSystem _rts = default!;
    [Dependency] private ExamineSystem _examine = default!;
    [Dependency] private ServerRtsHtnBridgeSystem _htnBridge = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<RtsIssueOrderEvent>(OnIssueOrder);
        SubscribeNetworkEvent<RtsToggleModeEvent>(OnToggleMode);
    }

    private void OnIssueOrder(RtsIssueOrderEvent args, EntitySessionEventArgs ev)
    {
        if (ev.SenderSession.AttachedEntity is not { } user)
            return;

        if (!TryComp<RtsCommanderComponent>(user, out var commander) || !commander.IsActive)
            return;

        EntityUid? targetUid = null;
        if (args.TargetEntity is { } netTarget)
        {
            if (!TryGetEntity(netTarget, out targetUid))
                return;

            // Player PVS / range check for target entity
            if (!_examine.InRangeUnOccluded(user, targetUid.Value, commander.VisionRange))
                return;
        }

        if (!_rts.IsValidTargetForCommand((user, commander), args.Command, targetUid))
            return;

        var orderData = new RtsOrderData
        {
            Command = args.Command,
            TargetEntity = args.TargetEntity,
            TargetCoordinates = args.TargetCoordinates,
        };

        var isHold = args.Command.Id == "Hold";
        var isIdle = args.Command.Id == "Idle";

        foreach (var netUnit in commander.SelectedEntities)
        {
            if (!TryGetEntity(netUnit, out var unitUid) ||
                !TryComp<RtsControllableComponent>(unitUid.Value, out var controllable))
                continue;

            if (!_rts.CanControl((user, commander), (unitUid.Value, controllable)))
                continue;

            if (!_rts.CanExecuteCommand((unitUid.Value, controllable), args.Command))
                continue;

            if (!_rts.ValidateOrderEvent(user, unitUid.Value, args.Command, targetUid))
                continue;

            var orderComp = EnsureComp<RtsOrderComponent>(unitUid.Value);

            if (isHold || isIdle)
            {
                // Hold/Idle cancel the active order and clear the entire queue.
                orderComp.OrderQueue.Clear();
                orderComp.CurrentOrder = null;
                _htnBridge.ScheduleClearOrder(unitUid.Value, args.Command.Id);
            }
            else if (args.Queue && orderComp.CurrentOrder != null && orderComp.CurrentOrder.Command.Id is not ("Hold" or "Idle"))
            {
                orderComp.OrderQueue.Enqueue(orderData);
            }
            else
            {
                orderComp.OrderQueue.Clear();
                orderComp.CurrentOrder = orderData;

                var issuedEv = new RtsOrderIssuedEvent(orderData);
                RaiseLocalEvent(unitUid.Value, ref issuedEv);
            }

            Dirty(unitUid.Value, orderComp);
        }
    }

    private void OnToggleMode(RtsToggleModeEvent args, EntitySessionEventArgs ev)
    {
        if (ev.SenderSession.AttachedEntity is not { } user)
            return;

        if (!TryComp<RtsCommanderComponent>(user, out var commander))
            return;

        _rts.SetCommanderActive((user, commander), args.Active);
    }
}
