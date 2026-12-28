using System.Numerics;
using Content.Shared.Billiards;
using Content.Shared.Hands.EntitySystems;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.Client.Billiards;

public sealed class BilliardAimOverlay(
    IEntityManager entMan,
    IPlayerManager player,
    IEyeManager eye,
    BilliardAimSystem aim) : Overlay
{
    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    private Vector2 _ballPos;
    private Vector2 _dir;
    private MapId _map;

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (aim.Target is not { } ball || player.LocalEntity is not { } user || !entMan.EntityExists(ball))
            return;

        // Після удару кий лишається на місці, а не летить за кулею
        if (aim.State != CueState.FollowThrough)
        {
            var transform = entMan.System<SharedTransformSystem>();
            var from = transform.GetMapCoordinates(user);
            var to = transform.GetMapCoordinates(ball);
            var diff = to.Position - from.Position;

            if (from.MapId != to.MapId || diff.LengthSquared() < 0.001f)
                return;

            _ballPos = to.Position;
            _dir = Vector2.Normalize(diff);
            _map = to.MapId;
        }

        if (_map != args.MapId)
            return;

        var handle = args.WorldHandle;

        if (aim.State is CueState.Idle or CueState.Charging)
            DrawAim(handle, user, ball);

        if (aim.State != CueState.Idle)
            DrawCue(handle, _ballPos, _dir, aim.Gap);

        if (aim.State is CueState.Idle or CueState.Charging)
            DrawPowerBar(handle);
    }

    private void DrawAim(DrawingHandleWorld handle, EntityUid user, EntityUid ball)
    {
        var hands = entMan.System<SharedHandsSystem>();
        var level = entMan.TryGetComponent<BilliardCueComponent>(hands.GetActiveItem(user), out var cue)
            ? cue.DebugLevel
            : 0;

        if (level > 0)
        {
            // До замаху показуємо прогноз для середньої сили
            var power = aim.Power;
            entMan.System<BilliardPredictionSystem>().Draw(handle, ball, _dir, power, level);
            return;
        }

        var length = 0.3f + 0.5f * aim.Power;
        for (var d = 0.06f; d < length; d += 0.1f)
        {
            handle.DrawLine(_ballPos + _dir * d, _ballPos + _dir * (d + 0.05f), Color.White);
        }
    }

    public static void DrawCue(DrawingHandleWorld handle, Vector2 ballPos, Vector2 dir, float gap)
    {
        var tip = ballPos - dir * gap;
        var angle = new Angle(-dir);

        void Part(float start, float end, float width, Color color)
        {
            var box = new Box2(start, -width / 2, end, width / 2).Translated(tip);
            handle.DrawRect(new Box2Rotated(box, angle, tip), color);
        }

        Part(0f, 0.015f, 0.022f, Color.FromHex("#3A7BC8"));    // наклейка
        Part(0.015f, 0.05f, 0.022f, Color.FromHex("#EDE6D6")); // наконечник
        Part(0.05f, 0.45f, 0.028f, Color.FromHex("#D9A866"));  // древко
        Part(0.45f, 0.68f, 0.038f, Color.FromHex("#4A2414"));  // руків'я
    }

    private void DrawPowerBar(DrawingHandleWorld handle)
    {
        var rotation = -eye.CurrentEye.Rotation;
        var origin = _ballPos + rotation.RotateVec(new Vector2(0f, 0.14f));

        var back = new Box2(-0.16f, -0.025f, 0.16f, 0.025f).Translated(origin);
        handle.DrawRect(new Box2Rotated(back, rotation, origin), Color.Black.WithAlpha(0.7f));

        var fill = new Box2(-0.15f, -0.015f, -0.15f + 0.3f * aim.Power, 0.015f).Translated(origin);
        var color = Color.InterpolateBetween(Color.LimeGreen, Color.Red, aim.Power);
        handle.DrawRect(new Box2Rotated(fill, rotation, origin), color);
    }
}
