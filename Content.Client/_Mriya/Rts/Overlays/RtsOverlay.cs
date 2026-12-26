using System.Numerics;
using Content.Client._Mriya.Rts.Systems;
using Content.Shared._Mriya.Rts.Components;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Maths;

namespace Content.Client._Mriya.Rts.Overlays;

/// <summary>
/// Renders world-space RTS selection rings and chained order lines for selected units.
/// </summary>
public sealed class RtsOverlay : Overlay
{
    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    private IEntityManager _entManager;
    private ClientRtsSystem _rtsClient;
    private SharedTransformSystem _transform;

    private static readonly Color SelectionColor = Color.LimeGreen;
    private static readonly Color OrderLineColor = Color.Aqua.WithAlpha(0.65f);
    private static readonly Color QueuedOrderLineColor = Color.LimeGreen.WithAlpha(0.65f);
    private static readonly Color AttackLineColor = Color.Red.WithAlpha(0.75f);

    public RtsOverlay(IEntityManager entManager, ClientRtsSystem rtsClient)
    {
        _entManager = entManager;
        _rtsClient = rtsClient;
        _transform = entManager.System<SharedTransformSystem>();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (!_rtsClient.TryGetActiveCommander(out var commander))
            return;

        var handle = args.WorldHandle;

        // Draw selection rings and chained order lines for selected units.
        foreach (var netEnt in commander.Comp.SelectedEntities)
        {
            if (!_entManager.TryGetEntity(netEnt, out var uid) ||
                !_entManager.TryGetComponent<RtsControllableComponent>(uid.Value, out var controllable))
                continue;

            var unitPos = _transform.GetWorldPosition(uid.Value);
            handle.DrawCircle(unitPos, controllable.SelectionRadius, SelectionColor, filled: false);

            if (!_entManager.TryGetComponent<RtsOrderComponent>(uid.Value, out var orderComp) ||
                orderComp.CurrentOrder is not { } order)
                continue;

            var lastPos = DrawOrderLine(handle, unitPos, order, isQueued: false);

            foreach (var queued in orderComp.OrderQueue)
            {
                lastPos = DrawOrderLine(handle, lastPos, queued, isQueued: true);
            }
        }
    }

    private Vector2 DrawOrderLine(DrawingHandleWorld handle, Vector2 startPos, RtsOrderData order, bool isQueued)
    {
        var isAttack = order.Command.Id == ClientRtsInputSystem.DefaultAttackCommand.Id;
        Color color;

        if (isQueued)
            color = QueuedOrderLineColor;
        else
            color = isAttack ? AttackLineColor : OrderLineColor;

        if (order.TargetEntity is { } netTarget && _entManager.TryGetEntity(netTarget, out var targetUid))
        {
            var targetPos = _transform.GetWorldPosition(targetUid.Value);
            handle.DrawLine(startPos, targetPos, color);
            handle.DrawCircle(targetPos, isQueued ? 0.15f : 0.2f, color, filled: false);
            return targetPos;
        }

        if (order.TargetCoordinates is { } netCoords)
        {
            var coords = _entManager.GetCoordinates(netCoords);
            if (!coords.IsValid(_entManager))
                return startPos;

            var targetPos = _transform.ToMapCoordinates(coords).Position;
            handle.DrawLine(startPos, targetPos, color);
            handle.DrawCircle(targetPos, isQueued ? 0.12f : 0.15f, color, filled: true);
            return targetPos;
        }

        return startPos;
    }
}
