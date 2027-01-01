using Content.Shared._Mriya.StationScore;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Put on a station entity to calculate its construction score.
/// </summary>
[RegisterComponent, Access(typeof(MRStationScoreSystem))]
public sealed partial class MRStationScoreComponent : Component
{
    [DataField(required: true)]
    public ProtoId<MRStationScoreConfigPrototype> Config;

    /// <summary>
    /// MR. Score from the last calculation.
    /// </summary>
    [ViewVariables]
    public float Score;

    /// <summary>
    /// MR. Full breakdown of the last calculation, sent to terminals.
    /// </summary>
    [ViewVariables]
    public MRStationScoreBoundUserInterfaceState? LastResult;

    /// <summary>
    /// MR. Score set by an admin for testing (mrsetscore). Replaces the calculated score while set.
    /// </summary>
    [ViewVariables]
    public float? AdminOverride;

    /// <summary>
    /// MR. Station value at round start, subtracted from the score (config SubtractStartScore).
    /// </summary>
    [ViewVariables]
    public float? StartScore;

    /// <summary>
    /// MR. Calculated station value before the starting value is subtracted, for the admin command.
    /// </summary>
    [ViewVariables]
    public float RawScore;

    /// <summary>
    /// MR. When the starting value is taken.
    /// </summary>
    [ViewVariables]
    public TimeSpan? StartScoreAt;

    /// <summary>
    /// MR. Trash in rooms and enclosed tiles of each grid when the starting value was taken
    /// (hint tasks: cleaning progress and new rooms).
    /// </summary>
    [ViewVariables]
    public int StartTrash;

    [ViewVariables]
    public Dictionary<EntityUid, HashSet<Vector2i>>? StartEnclosed;

    /// <summary>
    /// MR. Rooms named by a beacon at the last calculation, with what stands in them (hint tasks "room + equipment").
    /// </summary>
    [ViewVariables]
    public List<MRRoomSnapshot> RoomSnapshots = new();

    /// <summary>
    /// MR. Shapes of the rooms of the last calculation, for the construction map.
    /// </summary>
    [ViewVariables]
    public List<MRRoomShape> RoomShapes = new();

    [ViewVariables]
    public TimeSpan NextUpdate;

    [ViewVariables]
    public TimeSpan NextManualRefresh;
}

/// <summary>
/// MR. Terminal that shows the score of the station it stands on.
/// </summary>
[RegisterComponent]
public sealed partial class MRStationScoreConsoleComponent : Component;

/// <summary>
/// MR. Raised on the station after its score was recalculated.
/// </summary>
[ByRefEvent]
public readonly record struct MRStationScoreCalculatedEvent(float Score);

/// <summary>
/// MR. Raised on the station during the calculation, before the total is final:
/// direction bonuses add their points here. <see cref="EnclosedTiles"/> counts tiles of closed rooms by tile id.
/// </summary>
[ByRefEvent]
public record struct MRStationScoreBonusEvent(
    Dictionary<string, int> EnclosedTiles,
    List<MRRoomScoreData> Rooms,
    HashSet<EntityUid> Grids)
{
    public float Bonus;
    public readonly List<MRPassiveBonusData> Lines = new();
}

/// <summary>
/// MR. Raised on the station before the terminal state is sent, so other systems can add their data.
/// </summary>
[ByRefEvent]
public readonly record struct MRStationScoreUiStateEvent(MRStationScoreBoundUserInterfaceState State);

/// <summary>
/// MR. A room named by a station beacon: its type and the entities on its tiles.
/// </summary>
public sealed class MRRoomSnapshot
{
    public ProtoId<MRRoomTypePrototype> RoomType;
    public readonly List<EntityUid> Entities = new();
    public int Lights;
}

/// <summary>
/// MR. A room of the last calculation: its grid, floor tiles, the walls and doors around it, and its data.
/// </summary>
public sealed class MRRoomShape(EntityUid grid, List<Vector2i> tiles, List<Vector2i> walls, MRRoomScoreData data)
{
    public readonly EntityUid Grid = grid;
    public readonly List<Vector2i> Tiles = tiles;
    public readonly List<Vector2i> Walls = walls;
    public readonly MRRoomScoreData Data = data;
}
