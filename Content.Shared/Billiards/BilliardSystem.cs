using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Weapons.Melee.Components;
using Robust.Shared.Network;
using Robust.Shared.Physics.Events;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Physics.Collision.Shapes;

namespace Content.Shared.Billiards;

public sealed partial class BilliardSystem : EntitySystem
{
    [Dependency] private SharedStorageSystem _storage = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private INetManager _net = default!;

    [SubscribeLocalEvent]
    private void OnTableCollide(Entity<BilliardTableComponent> ent, ref StartCollideEvent args)
    {
        if (!args.OurFixtureId.StartsWith("pocket_"))
            return;

        var ballUid = args.OtherEntity;

        if (!HasComp<BilliardBallComponent>(ballUid))
            return;

        if (!TryComp<StorageComponent>(ent.Owner, out var storage))
            return;

        if (!_net.IsServer || args.OurFixture.Shape is not PhysShapeCircle circle)
            return;

        var start = _transform.GetMapCoordinates(ballUid);
        var pocketPos = _transform.GetWorldPosition(ent.Owner)
                        + _transform.GetWorldRotation(ent.Owner).RotateVec(circle.Position);

        if (_storage.Insert(ent.Owner, ballUid, out _, null, storage))
        {
            var ev = new BallPocketedEvent(GetNetEntity(ballUid), start, new MapCoordinates(pocketPos, start.MapId));
            RaiseNetworkEvent(ev, Filter.Pvs(ent.Owner));
        }
    }

    [SubscribeLocalEvent]
    private void OnAttemptMeleeThrowOnHit(Entity<BilliardCueComponent> ent, ref AttemptMeleeThrowOnHitEvent args)
    {
        if (!HasComp<BilliardBallComponent>(args.Target))
            args.Cancelled = true;
    }
}
