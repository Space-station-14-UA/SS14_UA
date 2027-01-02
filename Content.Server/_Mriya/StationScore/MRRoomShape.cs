using Content.Shared._Mriya.StationScore;

namespace Content.Server._Mriya.StationScore;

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
