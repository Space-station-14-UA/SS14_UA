using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Shared.Billiards;
using Robust.Client.Graphics;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Collision.Shapes;
using Robust.Shared.Physics.Components;

namespace Content.Client.Billiards;

public sealed partial class BilliardPredictionSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedContainerSystem _container = default!;

    // Мають збігатися з сервером
    private const float MinSpeed = 0.4f;
    private const float MaxSpeed = 4f;
    private const float Deceleration = 0.15f; // 0, якщо не додавали BilliardRollSystem
    private const float BounceThreshold = 0.1f; // physics.velocitythreshold
    private const float Restitution = 0.85f;
    private const float Radius = 0.042f;
    private const float Step = 1f / 480f;

    private sealed class Ball
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Damping;
        public int Hits;
        public bool Gone;
        public bool Done;
        public bool Pocketed;
        public List<Vector2> Path = new();
        public List<Vector2> Marks = new();
    }

    private readonly List<Ball> _balls = new();
    private readonly List<Box2> _walls = new();
    private readonly List<(Vector2 Pos, float Radius)> _pockets = new();

    public void Draw(DrawingHandleWorld handle, EntityUid target, Vector2 dir, float power, int level)
    {
        var map = Transform(target).MapID;
        CollectTables(map);
        var main = CollectBalls(map, target);
        if (main == null)
            return;

        main.Vel = dir * (MinSpeed + (MaxSpeed - MinSpeed) * power);
        Simulate(level);

        foreach (var ball in _balls)
        {
            if (ball.Path.Count == 0 || ball != main && level < 2)
                continue;

            var color = ball == main ? Color.White : Color.Yellow;
            var last = ball.Path[0];
            foreach (var point in ball.Path)
            {
                handle.DrawLine(last, point, color.WithAlpha(0.8f));
                last = point;
            }

            handle.DrawLine(last, ball.Pos, color.WithAlpha(0.8f));

            foreach (var mark in ball.Marks)
            {
                handle.DrawCircle(mark, 0.012f, Color.Cyan);
            }

            // Кільце: де куля зупиниться (зелене = у лузі)
            if (ball.Pocketed || ball.Vel == Vector2.Zero)
                handle.DrawCircle(ball.Pos, Radius, ball.Pocketed ? Color.LimeGreen : color, false);
        }
    }

    private void CollectTables(MapId map)
    {
        _walls.Clear();
        _pockets.Clear();

        var query = EntityQueryEnumerator<BilliardTableComponent, FixturesComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var fixtures, out var xform))
        {
            if (xform.MapID != map)
                continue;

            var pos = _transform.GetWorldPosition(uid);
            var rot = _transform.GetWorldRotation(uid);
            var physics = new Robust.Shared.Physics.Transform(pos, (float)rot.Theta);

            foreach (var (id, fixture) in fixtures.Fixtures)
            {
                if (id.StartsWith("pocket_") && fixture.Shape is PhysShapeCircle circle)
                    _pockets.Add((pos + rot.RotateVec(circle.Position), circle.Radius));
                else if (fixture.Hard)
                    _walls.Add(fixture.Shape.ComputeAABB(physics, 0));
            }
        }
    }

    private Ball? CollectBalls(MapId map, EntityUid target)
    {
        _balls.Clear();
        Ball? main = null;

        var query = EntityQueryEnumerator<BilliardBallComponent, PhysicsComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var body, out var xform))
        {
            if (xform.MapID != map || _container.IsEntityInContainer(uid))
                continue;

            var ball = new Ball { Pos = _transform.GetWorldPosition(uid), Damping = body.LinearDamping };
            _balls.Add(ball);

            if (uid == target)
                main = ball;
        }

        return main;
    }

    private void Simulate(int level)
    {
        for (var step = 0; step < 4000; step++)
        {
            var moving = false;

            foreach (var ball in _balls)
            {
                if (ball.Gone || ball.Done || ball.Vel == Vector2.Zero)
                    continue;

                moving = true;
                if (ball.Path.Count == 0 || step % 8 == 0)
                    ball.Path.Add(ball.Pos);

                ball.Pos += ball.Vel * Step;

                var speed = ball.Vel.Length();
                var next = MathF.Max(0f, speed * (1f - ball.Damping * Step) - Deceleration * Step);
                ball.Vel = next < 0.02f ? Vector2.Zero : ball.Vel * (next / speed);

                CheckPockets(ball);
                if (ball.Gone)
                    continue;

                CheckWalls(ball, level);
                CheckBalls(ball, level);
            }

            if (!moving)
                break;
        }
    }

    private void CheckPockets(Ball ball)
    {
        foreach (var pocket in _pockets)
        {
            if (Vector2.Distance(ball.Pos, pocket.Pos) > pocket.Radius + Radius)
                continue;

            ball.Pos = pocket.Pos;
            ball.Gone = ball.Pocketed = true;
            return;
        }
    }

    private void CheckWalls(Ball ball, int level)
    {
        foreach (var wall in _walls)
        {
            var closest = Vector2.Clamp(ball.Pos, wall.BottomLeft, wall.TopRight);
            var diff = ball.Pos - closest;
            var dist = diff.Length();
            if (dist >= Radius || dist < 0.0001f)
                continue;

            var normal = diff / dist;
            ball.Pos = closest + normal * Radius;

            var into = Vector2.Dot(ball.Vel, normal);
            if (into >= 0f)
                continue;

            var bounce = -into > BounceThreshold ? Restitution : 0f;
            ball.Vel -= normal * ((1f + bounce) * into);
            AddHit(ball, level);
        }
    }

    private void CheckBalls(Ball ball, int level)
    {
        foreach (var other in _balls)
        {
            if (other == ball || other.Gone)
                continue;

            var diff = other.Pos - ball.Pos;
            var dist = diff.Length();
            if (dist >= Radius * 2 || dist < 0.0001f)
                continue;

            var normal = diff / dist;
            var closing = Vector2.Dot(ball.Vel - other.Vel, normal);
            if (closing <= 0f)
                continue;

            var bounce = closing > BounceThreshold ? Restitution : 0f;
            var impulse = normal * ((1f + bounce) * closing / 2f);
            ball.Vel -= impulse;
            other.Vel += impulse;
            other.Done = false;
            AddHit(ball, level);
        }
    }

    private static void AddHit(Ball ball, int level)
    {
        ball.Marks.Add(ball.Pos);
        if (++ball.Hits >= level)
            ball.Done = true; // далі цю кулю не прораховуємо
    }
}
