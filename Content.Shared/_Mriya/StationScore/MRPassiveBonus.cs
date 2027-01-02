using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. Passive score bonus of a direction (DESIGN.md 5.2, "Вибір напрямку на 1000").
/// Counted by the server on every score calculation, from the moment the direction is chosen.
/// </summary>
[ImplicitDataDefinitionForInheritors]
public abstract partial class MRPassiveBonus
{
    /// <summary>
    /// MR. Line on the terminal.
    /// </summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// MR. The bonus never goes above this; 0 means no cap.
    /// </summary>
    [DataField]
    public float Cap;
}

/// <summary>
/// MR. Engineering: points for every different type of power generation that works now.
/// </summary>
public sealed partial class MRPowerTypesBonus : MRPassiveBonus
{
    [DataField]
    public float PerType = 150f;

    /// <summary>
    /// MR. A generator works if it gives at least this much power (watts).
    /// </summary>
    [DataField]
    public float MinSupply = 1f;

    [DataField(required: true)]
    public List<MRPowerType> Types = new();

    /// <summary>
    /// MR. Name of one more type: any other working generator not in <see cref="Types"/>. Null: not counted.
    /// </summary>
    [DataField]
    public LocId? OtherName;
}

[DataDefinition]
public sealed partial class MRPowerType
{
    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// MR. Generators of this type; children of these prototypes count too.
    /// </summary>
    [DataField(required: true)]
    public List<EntProtoId> Prototypes = new();
}

/// <summary>
/// MR. Agrarian: points for every cold box or locker on the station (loose ones too)
/// and for every finished cold storage room.
/// </summary>
public sealed partial class MRColdStorageBonus : MRPassiveBonus
{
    [DataField]
    public float PerStorage = 20f;

    /// <summary>
    /// MR. Cold boxes and lockers; children of these prototypes count too.
    /// </summary>
    [DataField]
    public List<EntProtoId> Storages = new();

    [DataField]
    public float PerRoom = 150f;

    [DataField]
    public ProtoId<MRRoomTypePrototype>? RoomType;
}

/// <summary>
/// MR. Entertainment: every wooden floor tile inside rooms and every wooden object on the station is worth more.
/// </summary>
public sealed partial class MRWoodBonus : MRPassiveBonus
{
    /// <summary>
    /// MR. Extra points for one tile of these floors inside a closed room.
    /// </summary>
    [DataField]
    public Dictionary<string, float> Tiles = new();

    [DataField]
    public List<MRPricedObject> Objects = new();
}

[DataDefinition]
public sealed partial class MRPricedObject
{
    /// <summary>
    /// MR. Children of this prototype count too.
    /// </summary>
    [DataField(required: true)]
    public EntProtoId Prototype;

    [DataField(required: true)]
    public float Bonus;
}
