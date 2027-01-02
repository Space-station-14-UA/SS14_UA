using System.Linq;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Atmos;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Corridors (author's rules): a room at least <see cref="MRStationScoreConfigPrototype.CorridorRatio"/> times
/// longer than wide, from <see cref="MRStationScoreConfigPrototype.CorridorMinWidth"/> to
/// <see cref="MRStationScoreConfigPrototype.CorridorMaxWidth"/> tiles wide, or a hall
/// of any shape with <see cref="MRStationScoreConfigPrototype.HallMinDoors"/> doors. A room with a room type or
/// a beacon is what the beacon or the equipment says, not a corridor. Corridor things give a bonus.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    private void EvaluateCorridor(GridData grid, Region region, MRStationScoreConfigPrototype config)
    {
        var room = region.Data;
        room.Doors = CountDoors(grid, region);
        if (room.RoomType != null || room.BeaconProblem != null || region.BeaconTypeId != null)
            return;

        // MR. A passage one tile wide (an airlock vestibule, a gap behind machines) is not a corridor.
        var width = TypicalWidth(region);
        if (width < config.CorridorMinWidth)
            return;

        var length = (float) region.Tiles.Count / width;
        var narrow = width <= config.CorridorMaxWidth && length >= config.CorridorRatio * width;
        if (!narrow && room.Doors < config.HallMinDoors)
            return;

        room.Corridor = true;

        // MR. A corridor is named as a corridor, not by the things in it.
        room.CategoryRecognized = false;
        room.CategoryMultiplier = 1f;
        region.Category = -1;

        var items = region.Entities.Count(uid => IsCorridorItem(uid, config));
        foreach (var pos in Boundary(region))
        {
            if (grid.WallEntities.TryGetValue(pos, out var list))
                items += list.Count(uid => IsCorridorItem(uid, config));
        }

        room.CorridorItems = items;
        room.CorridorBonus = MathF.Min(config.MaxCorridorBonus, items * config.CorridorItemBonus);
    }

    /// <summary>
    /// MR. Typical width: for every tile the shorter of its row and column runs inside the room; the median of those.
    /// Works for bent corridors too, where the bounding box would be square.
    /// </summary>
    private static int TypicalWidth(Region region)
    {
        var widths = new List<int>(region.Tiles.Count);
        foreach (var pos in region.Tiles)
        {
            var horizontal = Run(region, pos, new Vector2i(1, 0)) + Run(region, pos, new Vector2i(-1, 0)) + 1;
            var vertical = Run(region, pos, new Vector2i(0, 1)) + Run(region, pos, new Vector2i(0, -1)) + 1;
            widths.Add(Math.Min(horizontal, vertical));
        }

        if (widths.Count == 0)
            return 1;

        widths.Sort();
        return widths[widths.Count / 2];
    }

    private static int Run(Region region, Vector2i pos, Vector2i step)
    {
        var count = 0;
        var next = pos + step;
        while (region.Contains(next))
        {
            count++;
            next += step;
        }

        return count;
    }

    /// <summary>
    /// MR. Doors (airlocks and windoors) that lead out of the room.
    /// </summary>
    private static int CountDoors(GridData grid, Region region)
    {
        return Boundary(region).Count(grid.Airlocks.Contains);
    }

    /// <summary>
    /// MR. Tiles next to the room that are not in it: its walls, windows and doors.
    /// </summary>
    private static HashSet<Vector2i> Boundary(Region region)
    {
        var result = new HashSet<Vector2i>();
        foreach (var pos in region.Tiles)
        {
            foreach (var dir in Cardinals)
            {
                var next = pos + dir.CardinalToIntVec();
                if (!region.Contains(next))
                    result.Add(next);
            }
        }

        return result;
    }

    /// <summary>
    /// MR. For the construction map: the walls around the room with the corner tiles too, so the outline is closed.
    /// </summary>
    private static List<Vector2i> Outline(Region region)
    {
        var result = new HashSet<Vector2i>();
        foreach (var pos in region.Tiles)
        {
            for (var x = -1; x <= 1; x++)
            for (var y = -1; y <= 1; y++)
            {
                var next = pos + new Vector2i(x, y);
                if (!region.Contains(next))
                    result.Add(next);
            }
        }

        return result.ToList();
    }

    private bool IsCorridorItem(EntityUid uid, MRStationScoreConfigPrototype config)
    {
        if (config.CorridorItems.Count == 0 || MetaData(uid).EntityPrototype is not { } proto)
            return false;

        foreach (var wanted in config.CorridorItems)
        {
            if (!_parentCache.TryGetValue((proto.ID, wanted), out var match))
            {
                match = _proto.EnumerateAllParents<EntityPrototype>(proto.ID, includeSelf: true)
                    .Any(p => p.id == wanted.Id);
                _parentCache[(proto.ID, wanted)] = match;
            }

            if (match)
                return true;
        }

        return false;
    }
}
