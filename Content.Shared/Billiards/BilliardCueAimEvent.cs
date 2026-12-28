using Robust.Shared.Serialization;

namespace Content.Shared.Billiards;

[Serializable, NetSerializable]
public enum CueNetState : byte
{
    None,
    Charging,
    Striking
}

[Serializable, NetSerializable]
public sealed class BilliardCueAimEvent(NetEntity user, NetEntity ball, CueNetState state, float power) : EntityEventArgs
{
    public readonly NetEntity User = user; // заповнює сервер
    public readonly NetEntity Ball = ball;
    public readonly CueNetState State = state;
    public readonly float Power = power;
}
