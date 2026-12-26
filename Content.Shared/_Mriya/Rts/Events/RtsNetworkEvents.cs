using Content.Shared._Mriya.Rts.Prototypes;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Mriya.Rts.Events;

/// <summary>
/// Toggles RTS mode on or off from the client.
/// </summary>
[Serializable, NetSerializable]
public sealed class RtsToggleModeEvent : EntityEventArgs
{
    public bool Active;

    public RtsToggleModeEvent(bool active)
    {
        Active = active;
    }
}

/// <summary>
/// Requests selecting units (single click, Shift+click, or box select).
/// </summary>
[Serializable, NetSerializable]
public sealed class RtsSelectEntitiesEvent : EntityEventArgs
{
    public List<NetEntity> Entities;

    /// <summary>
    /// If true (Shift held), modifies the existing selection instead of replacing it.
    /// </summary>
    public bool Additive;

    /// <summary>
    /// If true alongside Additive, toggles already selected units off.
    /// </summary>
    public bool Toggle;

    public RtsSelectEntitiesEvent(List<NetEntity> entities, bool additive = false, bool toggle = false)
    {
        Entities = entities;
        Additive = additive;
        Toggle = toggle;
    }
}

/// <summary>
/// Clears the current unit selection.
/// </summary>
[Serializable, NetSerializable]
public sealed class RtsClearSelectionEvent : EntityEventArgs
{
}

/// <summary>
/// Issues a command to all currently selected units.
/// </summary>
[Serializable, NetSerializable]
public sealed class RtsIssueOrderEvent : EntityEventArgs
{
    public ProtoId<RtsCommandPrototype> Command;
    public NetEntity? TargetEntity;
    public NetCoordinates? TargetCoordinates;

    /// <summary>
    /// If true (Shift + right-click), appends the order to the queue instead of replacing the current one.
    /// </summary>
    public bool Queue;

    public RtsIssueOrderEvent(
        ProtoId<RtsCommandPrototype> command,
        NetEntity? targetEntity = null,
        NetCoordinates? targetCoordinates = null,
        bool queue = false)
    {
        Command = command;
        TargetEntity = targetEntity;
        TargetCoordinates = targetCoordinates;
        Queue = queue;
    }
}
