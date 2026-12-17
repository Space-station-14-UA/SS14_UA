using Content.Shared.Maps;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. All prices and multipliers of the station score, so it can be balanced without code changes.
/// </summary>
[Prototype("mrStationScoreConfig")]
public sealed partial class MRStationScoreConfigPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// MR. Price of a tile that is not listed in <see cref="TilePrices"/>.
    /// </summary>
    [DataField]
    public float DefaultTilePrice = 1f;

    /// <summary>
    /// MR. Price per tile type, tied to the cost of its materials.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<ContentTileDefinition>, float> TilePrices = new();

    /// <summary>
    /// MR. Multiplier for tiles inside a room fully closed by walls, windows and doors.
    /// </summary>
    [DataField]
    public float EnclosedMultiplier = 1.5f;

    /// <summary>
    /// MR. Anti-spam: this many tiles of one type count in full...
    /// </summary>
    [DataField]
    public int TileSoftCap = 300;

    /// <summary>
    /// MR. ...and every tile of that type above the cap counts with this factor.
    /// </summary>
    [DataField]
    public float OverflowFactor = 0.25f;

    /// <summary>
    /// MR. Room types that give a bonus multiplier when their working equipment is inside the room.
    /// </summary>
    [DataField]
    public List<ProtoId<MRRoomTypePrototype>> RoomTypes = new();

    /// <summary>
    /// MR. Room categories recognized by content.
    /// </summary>
    [DataField]
    public List<ProtoId<MRRoomCategoryPrototype>> Categories = new();

    /// <summary>
    /// MR. A room is recognized only if it has at least this part of its category's weight...
    /// </summary>
    [DataField]
    public float MinCompleteness = 0.4f;

    /// <summary>
    /// MR. ...and at least this part of all category weight in the room is of that category.
    /// </summary>
    [DataField]
    public float MinPurity = 0.6f;

    /// <summary>
    /// MR. Smaller rooms are not recognized by content.
    /// </summary>
    [DataField]
    public int CategoryMinTiles = 4;

    /// <summary>
    /// MR. Bonus for a pair of neighbouring rooms connected by a door, by evidence level (high, medium, low).
    /// </summary>
    [DataField]
    public Dictionary<string, float> AdjacencyBonus = new();

    /// <summary>
    /// MR. Most a room can get from all its neighbours together.
    /// </summary>
    [DataField]
    public float MaxAdjacencyBonus = 0.3f;

    /// <summary>
    /// MR. Both neighbours need at least this completeness (and power) for the bonus.
    /// </summary>
    [DataField]
    public float AdjacencyMinCompleteness = 0.5f;

    [DataField]
    public List<MRRoomAdjacencyPair> AdjacencyPairs = new();

    /// <summary>
    /// MR. How often the score is recalculated automatically.
    /// </summary>
    [DataField]
    public TimeSpan UpdateInterval = TimeSpan.FromSeconds(20);

    /// <summary>
    /// MR. Minimal time between recalculations requested from a terminal.
    /// </summary>
    [DataField]
    public TimeSpan ManualRefreshCooldown = TimeSpan.FromSeconds(5);
}
