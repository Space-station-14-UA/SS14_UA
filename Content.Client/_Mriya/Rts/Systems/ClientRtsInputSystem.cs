using Content.Client.Interactable;
using Content.Client.Interaction;
using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Events;
using Content.Shared._Mriya.Rts.Prototypes;
using Content.Shared.Input;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.Placement;
using Robust.Shared.Input;
using Robust.Shared.Input.Binding;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using System.Numerics;

namespace Content.Client._Mriya.Rts.Systems;

/// <summary>
/// Handles client-side RTS input, including unit selection, camera-aligned box selection,
/// direct right-click orders, and UI-triggered targeted commands.
/// </summary>
public sealed class ClientRtsInputSystem : EntitySystem
{
    private const float DragThresholdPixels = 8f;

    [Dependency] private ClientRtsSystem _rtsClient = default!;
    [Dependency] private IInputManager _input = default!;
    [Dependency] private IEyeManager _eye = default!;
    [Dependency] private IPlacementManager _placement = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    /// <summary>
    /// Whether the player is currently dragging a box selection rectangle.
    /// </summary>
    public bool IsDragging { get; private set; }

    /// <summary>
    /// Screen-space starting position of the current box selection drag.
    /// </summary>
    public Vector2 DragStartScreen { get; private set; }

    /// <summary>
    /// Screen-space ending position of the current or most recent box selection drag.
    /// </summary>
    public Vector2 DragEndScreen { get; private set; }

    /// <summary>
    /// Command selected from the UI that is waiting for a target left-click.
    /// </summary>
    public ProtoId<RtsCommandPrototype>? PendingCommand { get; private set; }

    /// <summary>
    /// Default command prototype used for move orders.
    /// </summary>
    public static readonly ProtoId<RtsCommandPrototype> DefaultMoveCommand = "Move";

    /// <summary>
    /// Default command prototype used for attack orders.
    /// </summary>
    public static readonly ProtoId<RtsCommandPrototype> DefaultAttackCommand = "Attack";

    /// <summary>
    /// Default command prototype used for hold position orders.
    /// </summary>
    public static readonly ProtoId<RtsCommandPrototype> DefaultHoldCommand = "Hold";

    /// <inheritdoc />
    public override void Initialize()
    {
        base.Initialize();

        CommandBinds.Builder
            .BindBefore(
                EngineKeyFunctions.UIClick,
                new PointerInputCmdHandler(OnLeftClick, outsidePrediction: true, ignoreUp: false),
                typeof(InteractionSystem))
            .BindBefore(
                EngineKeyFunctions.Use,
                new PointerInputCmdHandler(OnLeftClick, outsidePrediction: true, ignoreUp: false),
                typeof(InteractionSystem))
            .BindBefore(
                ContentKeyFunctions.ExamineEntity,
                new PointerInputCmdHandler(OnShiftLeftClick, outsidePrediction: true, ignoreUp: false),
                typeof(InteractionSystem))
            .BindBefore(
                EngineKeyFunctions.UIRightClick,
                new PointerInputCmdHandler(OnRightClick, outsidePrediction: true),
                typeof(InteractionSystem))
            .Register<ClientRtsInputSystem>();
    }

    /// <inheritdoc />
    public override void Shutdown()
    {
        base.Shutdown();
        CommandBinds.Unregister<ClientRtsInputSystem>();
    }

    /// <summary>
    /// Issues a Hold order to all currently selected units.
    /// </summary>
    public void IssueHoldOrder()
    {
        if (!_rtsClient.TryGetActiveCommander(out var commander) || commander.Comp.SelectedEntities.Count == 0)
            return;

        PendingCommand = null;
        RaiseNetworkEvent(new RtsIssueOrderEvent(DefaultHoldCommand, queue: false));
    }

    /// <summary>
    /// Executes a command triggered from the RTS command bar.
    /// Immediate commands are sent right away; targeted commands wait for the next left click.
    /// </summary>
    /// <param name="command">The command prototype triggered from the UI.</param>
    public void TriggerCommandFromUi(ProtoId<RtsCommandPrototype> command)
    {
        if (!_rtsClient.TryGetActiveCommander(out var commander) || commander.Comp.SelectedEntities.Count == 0)
            return;

        if (!_proto.TryIndex(command, out var cmdProto))
            return;

        if (cmdProto.TargetType == RtsTargetType.None)
        {
            PendingCommand = null;
            RaiseNetworkEvent(new RtsIssueOrderEvent(command, queue: _input.IsKeyDown(Keyboard.Key.Shift)));
            return;
        }

        PendingCommand = command;
    }

    /// <summary>
    /// Intercepts Shift + Left Click so it routes into RTS selection/ordering instead of opening examine UI.
    /// </summary>
    private bool OnShiftLeftClick(in PointerInputCmdHandler.PointerInputCmdArgs args)
    {
        if (_placement.IsActive || !_rtsClient.TryGetActiveCommander(out _))
            return false;

        return OnLeftClick(args);
    }

    /// <summary>
    /// Handles left-click actions for pending targeted commands, single-unit selection, and box selection.
    /// </summary>
    private bool OnLeftClick(in PointerInputCmdHandler.PointerInputCmdArgs args)
    {
        if (_placement.IsActive)
            return false;

        if (!_rtsClient.TryGetActiveCommander(out var commander))
            return false;

        var screenPos = _input.MouseScreenPosition.Position;
        var shiftHeld = _input.IsKeyDown(Keyboard.Key.Shift);

        // If a command was chosen from the UI, consume left click to issue it.
        if (PendingCommand is { } pending)
        {
            if (args.State == BoundKeyState.Down)
            {
                if (args.Coordinates.IsValid(EntityManager))
                {
                    var netTarget = args.EntityUid.IsValid() ? GetNetEntity(args.EntityUid) : (NetEntity?)null;
                    RaiseNetworkEvent(new RtsIssueOrderEvent(
                        pending,
                        targetEntity: netTarget,
                        targetCoordinates: GetNetCoordinates(args.Coordinates),
                        queue: shiftHeld));
                }

                if (!shiftHeld)
                    PendingCommand = null;

                return true;
            }

            return true;
        }

        if (args.State == BoundKeyState.Down)
        {
            IsDragging = true;
            DragStartScreen = screenPos;
            DragEndScreen = screenPos;
            return true;
        }

        if (args.State == BoundKeyState.Up && IsDragging)
        {
            IsDragging = false;
            DragEndScreen = screenPos;

            var delta = DragEndScreen - DragStartScreen;
            var selected = new List<NetEntity>();

            if (delta.LengthSquared() >= DragThresholdPixels * DragThresholdPixels)
            {
                // Screen-space (camera-aligned) box select.
                var screenBox = Box2.FromTwoPoints(DragStartScreen, DragEndScreen);
                var query = EntityQueryEnumerator<RtsControllableComponent, TransformComponent>();
                while (query.MoveNext(out var uid, out var controllable, out _))
                {
                    if (controllable.Faction != commander.Comp.Faction)
                        continue;

                    var worldPos = _transform.GetMapCoordinates(uid);
                    if (worldPos.MapId != _eye.CurrentMap)
                        continue;

                    var unitScreenPos = _eye.WorldToScreen(worldPos.Position);
                    if (screenBox.Contains(unitScreenPos))
                        selected.Add(GetNetEntity(uid));
                }

                RaiseNetworkEvent(new RtsSelectEntitiesEvent(selected, additive: shiftHeld, toggle: false));
                return true;
            }

            // Single click select.
            var targetEnt = args.EntityUid;
            if (targetEnt.IsValid() &&
                TryComp<RtsControllableComponent>(targetEnt, out var unitComp) &&
                unitComp.Faction == commander.Comp.Faction)
            {
                selected.Add(GetNetEntity(targetEnt));
                RaiseNetworkEvent(new RtsSelectEntitiesEvent(selected, additive: shiftHeld, toggle: shiftHeld));
            }
            else if (!shiftHeld)
            {
                RaiseNetworkEvent(new RtsClearSelectionEvent());
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Handles right-click actions to cancel a pending UI command or issue contextual Move/Attack orders.
    /// </summary>
    private bool OnRightClick(in PointerInputCmdHandler.PointerInputCmdArgs args)
    {
        if (_placement.IsActive || args.State != BoundKeyState.Down)
            return false;

        if (PendingCommand != null)
        {
            PendingCommand = null;
            return true;
        }

        if (!args.Coordinates.IsValid(EntityManager))
            return false;

        if (!_rtsClient.TryGetActiveCommander(out var commander) || commander.Comp.SelectedEntities.Count == 0)
            return false;

        var shiftHeld = _input.IsKeyDown(Keyboard.Key.Shift);
        var netCoords = GetNetCoordinates(args.Coordinates);

        if (args.EntityUid.IsValid() &&
            TryComp<RtsControllableComponent>(args.EntityUid, out var targetUnit) &&
            targetUnit.Faction != commander.Comp.Faction)
        {
            RaiseNetworkEvent(new RtsIssueOrderEvent(
                DefaultAttackCommand,
                targetEntity: GetNetEntity(args.EntityUid),
                targetCoordinates: netCoords,
                queue: shiftHeld));
            return true;
        }

        RaiseNetworkEvent(new RtsIssueOrderEvent(
            DefaultMoveCommand,
            targetEntity: null,
            targetCoordinates: netCoords,
            queue: shiftHeld));
        return true;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (!IsDragging)
            return;

        var mouseScreen = _input.MouseScreenPosition;
        if (mouseScreen.IsValid)
            DragEndScreen = mouseScreen.Position;
    }
}
