using Robust.Shared.Serialization;

namespace Content.Shared.Billiards;

[Serializable, NetSerializable]
public sealed class BilliardShotEvent(NetEntity ball, float power) : EntityEventArgs
{
    public readonly NetEntity Ball = ball;
    public readonly float Power = power;
}
