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
    /// MR. Score thresholds, shown on the terminal as the next goal. Rewards come in a later stage.
    /// </summary>
    [DataField]
    public List<float> Milestones = new();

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
