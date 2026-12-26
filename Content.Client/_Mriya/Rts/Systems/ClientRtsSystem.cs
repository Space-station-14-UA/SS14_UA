using Content.Client._Mriya.Rts.Overlays;
using Content.Shared._Mriya.Rts.Components;
using Robust.Client.Graphics;
using Robust.Client.Player;

namespace Content.Client._Mriya.Rts.Systems;

public sealed class ClientRtsSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlay = default!;
    [Dependency] private IPlayerManager _player = default!;

    private RtsOverlay _rtsOverlay = default!;
    private RtsScreenOverlay _rtsScreenOverlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _rtsOverlay = new RtsOverlay(EntityManager, this);
        _overlay.AddOverlay(_rtsOverlay);
        _rtsScreenOverlay = new RtsScreenOverlay(EntityManager, this);
        _overlay.AddOverlay(_rtsScreenOverlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _overlay.RemoveOverlay(_rtsOverlay);
        _overlay.RemoveOverlay(_rtsScreenOverlay);
    }

    /// <summary>
    /// Gets the local player's entity if they have an active RtsCommanderComponent.
    /// </summary>
    public bool TryGetActiveCommander(out Entity<RtsCommanderComponent> commander)
    {
        commander = default;

        if (_player.LocalEntity is not { } localEnt)
            return false;

        if (!TryComp<RtsCommanderComponent>(localEnt, out var comp) || !comp.IsActive)
            return false;

        commander = (localEnt, comp);
        return true;
    }
}
