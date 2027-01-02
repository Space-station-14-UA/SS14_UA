using Content.Shared.Atmos;
using Content.Shared.Maps;
using Content.Shared.Whitelist;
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
    /// MR. Grids of the station that are not part of the score: the trading outpost, the cargo shuttle and other
    /// grids the game adds to the station.
    /// </summary>
    [DataField]
    public EntityWhitelist? IgnoreGrids;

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
    /// MR. Factor for tiles of an area open to space (not a room): almost nothing.
    /// </summary>
    [DataField]
    public float OpenFactor = 0.01f;

    /// <summary>
    /// MR. Every enclosed room's multiplier is multiplied by this (DESIGN.md 4.4), so all rooms are worth more
    /// without changing each room type. 1.35 = +35%.
    /// </summary>
    [DataField]
    public float RoomMultiplierScale = 1f;

    /// <summary>
    /// MR. Biggest room that counts in full (25 x 25)...
    /// </summary>
    [DataField]
    public int MaxRoomTiles = 625;

    /// <summary>
    /// MR. ...every tile of a room above it counts with this factor.
    /// </summary>
    [DataField]
    public float OversizeFactor = 0.1f;

    /// <summary>
    /// MR. Fill: things in the room (furniture, machines, loose items) that count as its filling.
    /// </summary>
    [DataField]
    public EntityWhitelist? DecorWhitelist;

    /// <summary>
    /// MR. At most this many things of one prototype count, so the filling has to be varied.
    /// </summary>
    [DataField]
    public int DecorPerPrototype = 3;

    /// <summary>
    /// MR. Things per tile that give the full fill bonus...
    /// </summary>
    [DataField]
    public float DecorFullDensity = 0.4f;

    /// <summary>
    /// MR. ...and that bonus, e.g. 0.3 = +30%.
    /// </summary>
    [DataField]
    public float MaxDecorBonus = 0.3f;

    /// <summary>
    /// MR. Trash in the room: what counts as trash, penalty for each piece and its cap.
    /// </summary>
    [DataField]
    public EntityWhitelist? TrashWhitelist;

    [DataField]
    public float TrashPenalty = 0.03f;

    [DataField]
    public float MaxTrashPenalty = 0.3f;

    /// <summary>
    /// MR. Puddles in the room: penalty for each and its cap.
    /// </summary>
    [DataField]
    public float PuddlePenalty = 0.05f;

    [DataField]
    public float MaxPuddlePenalty = 0.3f;

    /// <summary>
    /// MR. Light: one working lamp is needed for this many tiles; with no light the room loses <see cref="MaxDarkPenalty"/>.
    /// </summary>
    [DataField]
    public int TilesPerLight = 20;

    [DataField]
    public float MaxDarkPenalty = 0.3f;

    /// <summary>
    /// MR. A bright room (at least <see cref="BrightFactor"/> times the lamps it needs) gets this bonus (0.05 = +5%).
    /// </summary>
    [DataField]
    public float BrightBonus;

    [DataField]
    public float BrightFactor = 2f;

    /// <summary>
    /// MR. Breathable air (DESIGN.md 4, stage 2): bonus for a room where every tile has good air (0.2 = +20%).
    /// A room with good air on half of its tiles gets half the bonus. 0 turns it off.
    /// </summary>
    [DataField]
    public float AirBonus;

    /// <summary>
    /// MR. Good air: pressure in kPa between these two.
    /// </summary>
    [DataField]
    public float AirMinPressure = 80f;

    [DataField]
    public float AirMaxPressure = 150f;

    /// <summary>
    /// MR. Good air: at least this much oxygen (partial pressure, kPa).
    /// </summary>
    [DataField]
    public float AirMinOxygen = 16f;

    /// <summary>
    /// MR. Good air: temperature in kelvins between these two.
    /// </summary>
    [DataField]
    public float AirMinTemperature = 273.15f;

    [DataField]
    public float AirMaxTemperature = 323.15f;

    /// <summary>
    /// MR. Good air: harmful gases may be present only below these partial pressures (kPa).
    /// </summary>
    [DataField]
    public Dictionary<Gas, float> AirMaxGases = new();

    /// <summary>
    /// MR. All penalties of a room together are capped by this.
    /// </summary>
    [DataField]
    public float MaxTotalPenalty = 0.6f;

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
    /// <summary>
    /// MR. A corridor is at least this many times longer than wide (length = tiles / typical width).
    /// </summary>
    [DataField]
    public float CorridorRatio = 2.5f;

    /// <summary>
    /// MR. A corridor (and a hall) is at least this wide (tiles).
    /// </summary>
    [DataField]
    public int CorridorMinWidth = 2;

    /// <summary>
    /// MR. A corridor is not wider than this (tiles).
    /// </summary>
    [DataField]
    public int CorridorMaxWidth = 5;

    /// <summary>
    /// MR. A room of any shape with this many doors is a hall, counted as a corridor.
    /// </summary>
    [DataField]
    public int HallMinDoors = 6;

    /// <summary>
    /// MR. Corridor bonus for each corridor thing in it or on its walls, and the cap.
    /// </summary>
    [DataField]
    public float CorridorItemBonus = 0.05f;

    [DataField]
    public float MaxCorridorBonus = 0.3f;

    /// <summary>
    /// MR. Corridor things: prototypes and their children.
    /// </summary>
    [DataField]
    public List<EntProtoId> CorridorItems = new();

    [DataField]
    public TimeSpan UpdateInterval = TimeSpan.FromSeconds(20);

    /// <summary>
    /// MR. The score counts from the station as it was at round start: its starting value is subtracted.
    /// </summary>
    [DataField]
    public bool SubtractStartScore;

    /// <summary>
    /// MR. Starting value of the station as a constant (DESIGN.md 4.1): the station is the same every round.
    /// After changing the map, prices or multipliers, start a round and take "station value now"
    /// from the server log (written when the starting value is fixed).
    /// Not set: the value is measured in the round after <see cref="StartScoreDelay"/>.
    /// </summary>
    [DataField]
    public float? StartScore;

    /// <summary>
    /// MR. Admins are told when the station value at round start differs from <see cref="StartScore"/> by more than this share.
    /// </summary>
    [DataField]
    public float StartScoreWarning = 0.1f;

    /// <summary>
    /// MR. The score may go below zero when the crew breaks what the station had at round start (DESIGN.md 4.1).
    /// </summary>
    [DataField]
    public bool AllowNegative;

    /// <summary>
    /// MR. How long after round start the score starts counting (lights and power must settle first).
    /// Until then the score is 0. At this moment the trash and enclosed tiles of the start are remembered for
    /// the hint tasks, and the starting value is measured if <see cref="StartScore"/> is not set.
    /// </summary>
    [DataField]
    public TimeSpan StartScoreDelay = TimeSpan.FromSeconds(30);

    /// <summary>
    /// MR. Minimal time between recalculations requested from a terminal.
    /// </summary>
    [DataField]
    public TimeSpan ManualRefreshCooldown = TimeSpan.FromSeconds(5);
}
