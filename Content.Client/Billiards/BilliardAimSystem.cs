using System;
using Content.Client.Gameplay;
using Content.Client.Viewport;
using Content.Shared.Billiards;
using Content.Shared.CombatMode;
using Content.Shared.Hands.EntitySystems;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Client.State;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Input;
using Content.Client.ContextMenu.UI;
using Robust.Shared.Input.Binding;
using Robust.Shared.Player;

namespace Content.Client.Billiards;

public enum CueState : byte
{
    Idle,
    Charging,
    Striking,
    FollowThrough
}

public sealed partial class BilliardAimSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IInputManager _input = default!;
    [Dependency] private IStateManager _state = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private IEyeManager _eye = default!;
    [Dependency] private InputSystem _inputSystem = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedCombatModeSystem _combat = default!;

    private const float StrikeSeconds = 0.1f;
    private const float FollowSeconds = 0.15f;
    private const float MinGap = 0.06f;
    private const float PullDistance = 0.22f;

    public EntityUid? Target { get; private set; }
    public CueState State { get; private set; }
    public float Power { get; private set; }

    /// <summary>Відстань від центру кулі до кінчика кия.</summary>
    public float Gap { get; private set; }

    private float _time;
    private float _strikeFrom;
    private bool _wasDown;
    private BilliardAimOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new BilliardAimOverlay(EntityManager, _player, _eye, this);
        _overlays.AddOverlay(_overlay);

        Power = 0.5f;
        SubscribeLocalEvent<ViewportScrollEvent>(OnScroll);

        CommandBinds.Builder
    .BindBefore(EngineKeyFunctions.UseSecondary,
        new PointerInputCmdHandler(OnCancelShot, outsidePrediction: true),
        typeof(EntityMenuUIController))
    .Register<BilliardAimSystem>();

    }

    private void OnScroll(ViewportScrollEvent ev)
    {
        var aiming = State == CueState.Charging || State == CueState.Idle && Target != null;
        if (!aiming || ev.Delta == 0f)
            return;

        Power = Math.Clamp(Power + MathF.Sign(ev.Delta) * 0.05f, 0f, 1f);

        if (State == CueState.Charging)
            SendAim(CueNetState.Charging); // щоб інші бачили новий замах
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
        CommandBinds.Unregister<BilliardAimSystem>();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var down = _inputSystem.CmdStates.GetState(EngineKeyFunctions.Use) == BoundKeyState.Down;
        var pressed = down && !_wasDown;
        _wasDown = down;

        if (_player.LocalEntity is not { } user
            || _combat.IsInCombatMode(user)
            || !HasComp<BilliardCueComponent>(_hands.GetActiveItem(user))
            || State != CueState.Idle && !Exists(Target))
        {
            Reset();
            return;
        }

        _time += frameTime;

        switch (State)
        {
            case CueState.Idle:
                Target = GetHoveredBall();
                if (pressed && Target != null)
                {
                    State = CueState.Charging;
                    _time = 0f;
                    Gap = MinGap + PullDistance * Power;
                    SendAim(CueNetState.Charging);
                }
                break;

            case CueState.Charging:
                if (down)
                {
                    Gap = MinGap + PullDistance * Power;
                }
                else
                {
                    State = CueState.Striking;
                    _strikeFrom = Gap;
                    _time = 0f;
                    SendAim(CueNetState.Striking);
                }
                break;

            case CueState.Striking:
                var t = MathF.Min(1f, _time / StrikeSeconds);
                Gap = _strikeFrom + (0.035f - _strikeFrom) * t * t; // розгін до кулі
                if (t >= 1f)
                {
                    // Куля стартує саме в момент дотику
                    RaiseNetworkEvent(new BilliardShotEvent(GetNetEntity(Target!.Value), Power));
                    State = CueState.FollowThrough;
                    _time = 0f;
                }
                break;

            case CueState.FollowThrough:
                if (_time >= FollowSeconds)
                    Reset();
                break;
        }
    }

    private bool OnCancelShot(in PointerInputCmdHandler.PointerInputCmdArgs args)
    {
        // false = не наш випадок, нехай відкривається контекстне меню
        if (args.State != BoundKeyState.Down || State != CueState.Charging)
            return false;

        Reset();
        return true;
    }

    private void Reset()
    {
        if (State is CueState.Charging or CueState.Striking)
            SendAim(CueNetState.None);

        State = CueState.Idle;
        Target = null;
    }

    private EntityUid? GetHoveredBall()
    {
        if (_state.CurrentState is not GameplayStateBase screen
            || _ui.CurrentlyHovered is not IViewportControl viewport
            || !_input.MouseScreenPosition.IsValid)
            return null;

        var pos = viewport.PixelToMap(_input.MouseScreenPosition.Position);
        var hovered = viewport is ScalingViewport scaling
            ? screen.GetClickedEntity(pos, scaling.Eye)
            : screen.GetClickedEntity(pos);

        return HasComp<BilliardBallComponent>(hovered) ? hovered : null;
    }

    private void SendAim(CueNetState state)
    {
        if (Target is { } ball && Exists(ball))
            RaiseNetworkEvent(new BilliardCueAimEvent(default, GetNetEntity(ball), state, Power));
        else
            RaiseNetworkEvent(new BilliardCueAimEvent(default, default, CueNetState.None, 0f));
    }
}
