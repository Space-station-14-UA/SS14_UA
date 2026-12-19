using Content.Shared.Whitelist;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. A room type (bar, workshop, hydroponics...). An enclosed room that has all the listed
/// working equipment gets the bonus multiplier for its tiles.
/// </summary>
[Prototype("mrRoomType")]
public sealed partial class MRRoomTypePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public float Multiplier = 2f;

    /// <summary>
    /// MR. Smaller rooms do not count as this room type.
    /// </summary>
    [DataField]
    public int MinTiles = 4;

    [DataField(required: true)]
    public List<MRRoomEquipmentEntry> Equipment = new();
}

[DataDefinition]
public sealed partial class MRRoomEquipmentEntry
{
    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// MR. Matching entity prototypes. Children of these prototypes match too.
    /// </summary>
    [DataField]
    public List<EntProtoId> Prototypes = new();

    /// <summary>
    /// MR. Alternative way to match equipment, by components or tags.
    /// </summary>
    [DataField]
    public EntityWhitelist? Whitelist;

    [DataField]
    public int Count = 1;

    /// <summary>
    /// MR. Equipment that uses power only counts when it is powered.
    /// </summary>
    [DataField]
    public bool RequirePower = true;

    /// <summary>
    /// MR. Only fixed (anchored) things count. Off by default: much furniture (wooden chairs...) stands loose,
    /// and machines count only when powered, which needs them anchored anyway.
    /// </summary>
    [DataField]
    public bool RequireAnchored;
}
