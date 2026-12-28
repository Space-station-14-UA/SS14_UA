using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Shared.Billiards;

[Serializable, NetSerializable]
public sealed class BallPocketedEvent(NetEntity ball, MapCoordinates start, MapCoordinates pocket) : EntityEventArgs
{
    public readonly NetEntity Ball = ball;
    public readonly MapCoordinates Start = start;
    public readonly MapCoordinates Pocket = pocket;
}
