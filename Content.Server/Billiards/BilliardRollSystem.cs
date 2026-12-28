using System;
using Content.Shared.Billiards;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server.Billiards;

public sealed partial class BilliardRollSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;

    private const float Deceleration = 0.15f; // м/с², опір сукна

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<BilliardBallComponent, PhysicsComponent>();
        while (query.MoveNext(out var uid, out _, out var body))
        {
            var speed = body.LinearVelocity.Length();
            if (speed <= 0f)
                continue;

            var newSpeed = MathF.Max(0f, speed - Deceleration * frameTime);
            _physics.SetLinearVelocity(uid, body.LinearVelocity * (newSpeed / speed), body: body);
        }
    }
}
