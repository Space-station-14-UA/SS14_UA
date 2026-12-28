using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Shared.Billiards;
using Robust.Client.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.Client.Billiards;

public sealed partial class BallPocketAnimationSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private const float Duration = 0.25f;

    private sealed class Falling
    {
        public EntityUid Ghost;
        public Vector2 Start;
        public Vector2 Pocket;
        public Vector2 Scale;
        public float Time;
    }

    private readonly List<Falling> _falling = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<BallPocketedEvent>(OnPocketed);
    }

    private void OnPocketed(BallPocketedEvent ev)
    {
        if (!TryGetEntity(ev.Ball, out var ball) || !TryComp<SpriteComponent>(ball, out var source))
            return;

        var ghost = Spawn(null, ev.Start);
        var sprite = AddComp<SpriteComponent>(ghost);
        _sprite.CopySprite((ball.Value, source), (ghost, sprite));
        _sprite.SetVisible((ghost, sprite), true);

        _falling.Add(new Falling
        {
            Ghost = ghost,
            Start = ev.Start.Position,
            Pocket = ev.Pocket.Position,
            Scale = sprite.Scale,
        });
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        for (var i = _falling.Count - 1; i >= 0; i--)
        {
            var fall = _falling[i];
            fall.Time += frameTime;
            var t = fall.Time / Duration;

            if (t >= 1f || !TryComp<SpriteComponent>(fall.Ghost, out var sprite))
            {
                QueueDel(fall.Ghost);
                _falling.RemoveAt(i);
                continue;
            }

            // Спершу затягує до центру, потім куля "провалюється"
            var pull = MathF.Min(1f, t * 2f);
            _transform.SetWorldPosition(fall.Ghost, Vector2.Lerp(fall.Start, fall.Pocket, pull));
            _sprite.SetScale((fall.Ghost, sprite), fall.Scale * (1f - 0.6f * t * t));

            var light = 1f - t;
            var alpha = MathF.Min(1f, (1f - t) * 2.5f);
            _sprite.SetColor((fall.Ghost, sprite), new Color(light, light, light, alpha));
        }
    }
}
