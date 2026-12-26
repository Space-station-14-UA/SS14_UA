using Content.Client._Mriya.Rts.Overlays;
using Content.Client._Mriya.Rts.UI;
using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Prototypes;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client._Mriya.Rts.Systems;

/// <summary>
/// Manages the client-side RTS command bar HUD.
/// </summary>
public sealed class ClientRtsUiSystem : EntitySystem
{
    [Dependency] private IUserInterfaceManager _uiManager = default!;
    [Dependency] private ClientRtsSystem _rtsClient = default!;
    [Dependency] private ClientRtsInputSystem _rtsInput = default!;

    private RtsCommandBar? _commandBar;
    private readonly List<ProtoId<RtsCommandPrototype>> _cachedCommands = new();
    private readonly List<ProtoId<RtsCommandPrototype>> _lastCommands = new();
    private int _lastSelectedCount = -1;
    private ProtoId<RtsCommandPrototype>? _lastPendingCommand;

    [Dependency] private readonly IOverlayManager _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay.AddOverlay(new RtsModeOverlay());
        _commandBar = new RtsCommandBar();
        _commandBar.OnCommandPressed += OnCommandButtonPressed;
        _uiManager.WindowRoot.AddChild(_commandBar);
        _commandBar.SetPositionLast();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlay.RemoveOverlay<RtsModeOverlay>();
        if (_commandBar != null)
        {
            _commandBar.OnCommandPressed -= OnCommandButtonPressed;
            _commandBar.Orphan();
            _commandBar = null;
        }
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_commandBar == null)
            return;

        if (_commandBar.Parent != _uiManager.WindowRoot)
        {
            _commandBar.Orphan();
            _uiManager.WindowRoot.AddChild(_commandBar);
            _commandBar.SetPositionLast();
        }

        if (!_rtsClient.TryGetActiveCommander(out var commander) ||
            commander.Comp.SelectedEntities.Count == 0)
        {
            _commandBar.Visible = false;
            _lastSelectedCount = 0;
            _lastCommands.Clear();
            _lastPendingCommand = null;
            return;
        }

        _cachedCommands.Clear();
        foreach (var netEnt in commander.Comp.SelectedEntities)
        {
            if (!TryGetEntity(netEnt, out var uid) ||
                !TryComp<RtsControllableComponent>(uid.Value, out var controllable))
                continue;

            foreach (var cmd in controllable.AllowedCommands)
            {
                if (!_cachedCommands.Contains(cmd))
                    _cachedCommands.Add(cmd);
            }
        }

        var selectedCount = commander.Comp.SelectedEntities.Count;
        var pending = _rtsInput.PendingCommand;
        var dirty = selectedCount != _lastSelectedCount ||
                    pending != _lastPendingCommand ||
                    !CommandsEqual(_cachedCommands, _lastCommands);

        _commandBar.Visible = _cachedCommands.Count > 0;

        if (!dirty)
            return;

        _lastSelectedCount = selectedCount;
        _lastPendingCommand = pending;
        _lastCommands.Clear();
        _lastCommands.AddRange(_cachedCommands);

        _commandBar.UpdateCommands(selectedCount, _lastCommands, pending);
        _commandBar.SetPositionLast();
    }

    private void OnCommandButtonPressed(ProtoId<RtsCommandPrototype> command)
    {
        _rtsInput.TriggerCommandFromUi(command);
    }

    private static bool CommandsEqual(
        List<ProtoId<RtsCommandPrototype>> a,
        List<ProtoId<RtsCommandPrototype>> b)
    {
        if (a.Count != b.Count)
            return false;

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
                return false;
        }

        return true;
    }
}
