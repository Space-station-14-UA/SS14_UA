using Content.Shared.ActionBlocker;
using Content.Shared.Billiards;
using Content.Shared.CombatMode;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;
using System;
using System.Numerics;

namespace Content.Server.Billiards;

public sealed partial class BilliardShotSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedCombatModeSystem _combat = default!;

    private const float MinSpeed = 0.4f;
    private const float MaxSpeed = 5f;
    private const float Range = 2.5f;

    private static readonly SoundSpecifier HitSound = new SoundPathSpecifier("/Audio/_Mriya/Billiards/ball_hit.ogg");

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<BilliardShotEvent>(OnShot);
        SubscribeLocalEvent<BilliardBallComponent, StartCollideEvent>(OnBallCollide);
    }

    private void OnShot(BilliardShotEvent ev, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } user
            || !TryGetEntity(ev.Ball, out var ball)
            || !HasComp<BilliardBallComponent>(ball)
            || !HasComp<BilliardCueComponent>(_hands.GetActiveItem(user))
            || !_blocker.CanInteract(user, ball)
            || _container.IsEntityInContainer(ball.Value)
            || !float.IsFinite(ev.Power)
            || _combat.IsInCombatMode(user))
            return;

        var from = _transform.GetMapCoordinates(user);
        var to = _transform.GetMapCoordinates(ball.Value);
        var diff = to.Position - from.Position;

        if (from.MapId != to.MapId || diff.Length() > Range || diff.LengthSquared() < 0.001f)
            return;

        var power = Math.Clamp(ev.Power, 0f, 1f);
        var speed = MinSpeed + (MaxSpeed - MinSpeed) * power;

        _physics.WakeBody(ball.Value);
        _physics.SetLinearVelocity(ball.Value, Vector2.Normalize(diff) * speed);
        PlayHit(ball.Value, speed);
    }

    private void OnBallCollide(Entity<BilliardBallComponent> ent, ref StartCollideEvent args)
    {
        if (!args.OtherFixture.Hard)
            return;

        // Дві кулі отримують подію обидві, а звук потрібен один
        if (HasComp<BilliardBallComponent>(args.OtherEntity) && ent.Owner.Id > args.OtherEntity.Id)
            return;

        var speed = (args.OurBody.LinearVelocity - args.OtherBody.LinearVelocity).Length();
        if (speed > 0.15f)
            PlayHit(ent.Owner, speed);
    }

    private void PlayHit(EntityUid uid, float speed)
    {
        var volume = -14f + 14f * Math.Clamp(speed / MaxSpeed, 0f, 1f);
        _audio.PlayPvs(HitSound, uid, AudioParams.Default.WithVolume(volume).WithVariation(0.06f));
    }
}
