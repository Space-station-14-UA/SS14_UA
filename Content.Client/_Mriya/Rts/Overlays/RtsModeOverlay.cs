using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Systems;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using System.Linq;
using System.Numerics;

namespace Content.Client._Mriya.Rts.Overlays;

public sealed partial class RtsModeOverlay : Overlay
{
    [Dependency] private IEntityManager _ent = default!;
    [Dependency] private IPlayerManager _player = default!;

    private readonly RtsSystem _rts;
    private readonly SharedTransformSystem _xform;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    private static readonly Color ControllableColor = new(0.25f, 0.95f, 0.45f, 1.0f);
    private static readonly Color SelectedColor = new(1.0f, 0.85f, 0.15f, 1.0f);
    private static readonly Color OutlineColor = Color.Black.WithAlpha(0.85f);

    private readonly Vector2[] _fillPoints = new Vector2[4];
    private readonly Vector2[] _diamondPoints = new Vector2[5];

    public RtsModeOverlay()
    {
        IoCManager.InjectDependencies(this);
        _rts = _ent.System<RtsSystem>();
        _xform = _ent.System<SharedTransformSystem>();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (_player.LocalEntity is not { } user)
            return;

        if (!_ent.TryGetComponent<RtsCommanderComponent>(user, out var commander) || !commander.IsActive)
            return;

        var handle = args.WorldHandle;
        var mapId = args.MapId;
        var worldBounds = args.WorldAABB;

        // Беремо зворотний кут камери, щоб осі завжди дивились "вгору" і "вправо" на екрані
        var invCamRot = -(args.Viewport.Eye?.Rotation ?? Angle.Zero);
        var upOffset = invCamRot.RotateVec(new Vector2(0f, 0.65f));
        var rightAxis = invCamRot.RotateVec(new Vector2(1f, 0f));
        var upAxis = invCamRot.RotateVec(new Vector2(0f, 1f));

        var query = _ent.EntityQueryEnumerator<RtsControllableComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var controllable, out var xform))
        {
            if (xform.MapID != mapId)
                continue;

            var worldPos = _xform.GetWorldPosition(xform);
            if (!worldBounds.Contains(worldPos))
                continue;

            if (!_rts.CanControl((user, commander), (uid, controllable)))
                continue;

            var isSelected = commander.SelectedEntities.Contains(_ent.GetNetEntity(uid));
            var color = isSelected ? SelectedColor : ControllableColor;

            var iconPos = worldPos + upOffset;
            var size = isSelected ? 0.12f : 0.16f;
            DrawDiamond(handle, iconPos, size, rightAxis, upAxis, color);
        }
    }

    private void DrawDiamond(
    DrawingHandleWorld handle,
    Vector2 center,
    float size,
    Vector2 rightAxis,
    Vector2 upAxis,
    Color color)
    {
        var top = center + upAxis * size;
        var right = center + rightAxis * size;
        var bottom = center - upAxis * size;
        var left = center - rightAxis * size;

        // 1. Заливка ромба (TriangleFan)
        _fillPoints[0] = top;
        _fillPoints[1] = right;
        _fillPoints[2] = bottom;
        _fillPoints[3] = left;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _fillPoints, color);

        // 2. Темна обводка по краю для контрасту на світлих тайлах
        _diamondPoints[0] = top;
        _diamondPoints[1] = right;
        _diamondPoints[2] = bottom;
        _diamondPoints[3] = left;
        _diamondPoints[4] = top;
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _diamondPoints, OutlineColor);
    }
}
