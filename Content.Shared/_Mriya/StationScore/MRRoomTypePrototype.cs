using Content.Shared.Whitelist;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. A room type (bar, workshop, hydroponics...). An enclosed room that has all the listed
/// working equipment gets the bonus multiplier for its tiles. A station beacon with one of
/// <see cref="BeaconAliases"/> in the room sets the claimed type for hints; to get the bonus,
/// the room must also have the equipment the type needs (DESIGN.md 4.3).
/// A type without equipment needs only the beacon.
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

    [DataField]
    public List<MRRoomEquipmentEntry> Equipment = new();

    /// <summary>
    /// MR. Beacon texts that name this room type (Ukrainian, English, variants). The type's own name always counts.
    /// Compared ignoring case, punctuation and extra spaces: exact match first, then the longest alias found
    /// as whole words in the text. The beacon only names the type: the bonus also needs <see cref="Equipment"/>.
    /// </summary>
    [DataField]
    public List<string> BeaconAliases = new();

    /// <summary>
    /// MR. A beacon alone gives the bonus (standard station rooms: bridge, offices...). <see cref="Equipment"/> then
    /// only lets the room be recognized without a beacon.
    /// </summary>
    [DataField]
    public bool BeaconAlone;

    /// <summary>
    /// MR. A room named by a beacon needs power (a powered machine or a working lamp) to count as this type.
    /// </summary>
    [DataField]
    public bool RequirePower = true;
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
