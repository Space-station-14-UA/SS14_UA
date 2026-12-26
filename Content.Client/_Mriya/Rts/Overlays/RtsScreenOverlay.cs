using Content.Client._Mriya.Rts.Systems;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Maths;

namespace Content.Client._Mriya.Rts.Overlays;

/// <summary>
/// Renders the RTS box-selection rectangle directly in screen space
/// so it is never distorted by camera rotation or UI window bounds.
/// </summary>
public sealed class RtsScreenOverlay : Overlay
{
    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    private IEntityManager _entManager;
    private ClientRtsSystem _rtsClient;

    private static readonly Color DragBoxFill = Color.LimeGreen.WithAlpha(0.15f);
    private static readonly Color DragBoxBorder = Color.LimeGreen.WithAlpha(0.85f);

    public RtsScreenOverlay(IEntityManager entManager, ClientRtsSystem rtsClient)
    {
        _entManager = entManager;
        _rtsClient = rtsClient;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (!_rtsClient.TryGetActiveCommander(out _))
            return;

        var inputSys = _entManager.System<ClientRtsInputSystem>();
        if (!inputSys.IsDragging)
            return;

        var p1 = inputSys.DragStartScreen;
        var p2 = inputSys.DragEndScreen;

        var box = new UIBox2(
            MathF.Min(p1.X, p2.X),
            MathF.Min(p1.Y, p2.Y),
            MathF.Max(p1.X, p2.X),
            MathF.Max(p1.Y, p2.Y));

        var handle = args.ScreenHandle;
        handle.DrawRect(box, DragBoxFill, filled: true);
        handle.DrawRect(box, DragBoxBorder, filled: false);
    }
}
