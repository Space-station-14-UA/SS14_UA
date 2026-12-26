using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Mriya.Rts.Prototypes;

[Serializable, NetSerializable]
public enum RtsTargetType : byte
{
    None,
    Coordinates,
    Entity,
    Both,
}

[Prototype("rtsCommand")]
public sealed partial class RtsCommandPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Localized display name for the command used in UI and tooltips.
    /// </summary>
    [DataField(required: true)]
    public LocId Name { get; private set; } = default!;

    /// <summary>
    /// The type of target accepted by this command.
    /// </summary>
    [DataField]
    public RtsTargetType TargetType { get; private set; } = RtsTargetType.Both;

    /// <summary>
    /// Key under which this command target is written to NPCBlackboard for HTN.
    /// </summary>
    [DataField]
    public string? HtnKey { get; private set; }

    /// <summary>
    /// Optional icon displayed on the command bar.
    /// </summary>
    [DataField]
    public SpriteSpecifier? Icon { get; private set; }

    /// <summary>
    /// Whether this command can target friendly entities.
    /// </summary>
    [DataField]
    public bool AllowFriendlyTarget { get; private set; } = true;

    /// <summary>
    /// Whether this command can target hostile entities.
    /// </summary>
    [DataField]
    public bool AllowEnemyTarget { get; private set; } = true;

    /// <summary>
    /// If true, issuing this command cancels the current order and clears the queue
    /// instead of being queued or executed as a target-based task (e.g. Hold, Idle).
    /// </summary>
    [DataField]
    public bool ClearsOrders { get; private set; }
}
