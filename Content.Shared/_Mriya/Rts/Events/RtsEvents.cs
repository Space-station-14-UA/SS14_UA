using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Prototypes;
using Content.Shared.Actions;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.Rts.Events;

/// <summary>
/// Raised on a controllable unit to allow external systems to veto an RTS order before it is applied.
/// </summary>
[ByRefEvent]
public record struct RtsValidateOrderEvent(
    EntityUid Commander,
    ProtoId<RtsCommandPrototype> Command,
    EntityUid? TargetEntity,
    bool Cancelled = false);

/// <summary>
/// Raised on a controllable unit after its active order has been updated or replaced.
/// </summary>
[ByRefEvent]
public readonly record struct RtsOrderIssuedEvent(RtsOrderData Order);

/// <summary>
/// Raised when the commander uses the hotbar action to toggle RTS mode.
/// </summary>
public sealed partial class RtsToggleModeActionEvent : InstantActionEvent
{
}

/// <summary>
/// Raised locally on the commander entity whenever RTS mode is enabled or disabled.
/// </summary>
[ByRefEvent]
public readonly record struct RtsModeToggledEvent(bool Active);
