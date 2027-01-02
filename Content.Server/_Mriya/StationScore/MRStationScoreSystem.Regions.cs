using System.Numerics;
using System.Linq;
using System.Text;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Chat.Managers;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Atmos;
using Content.Shared.Doors.Components;
using Content.Shared.Fluids.Components;
using Content.Shared.Light.Components;
using Content.Shared.Maps;
using Content.Shared.Pinpointer;
using Content.Shared.Stacks;
using Content.Shared.Station.Components;
using Content.Shared.Whitelist;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Finding rooms on a grid: tiles split by walls and doors into regions, with their entities and lamps.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    private GridData CollectGrid(Entity<MapGridComponent> grid)
    {
        var data = new GridData(grid);

        var tiles = _map.GetAllTilesEnumerator(grid, grid.Comp);
        while (tiles.MoveNext(out var tileRef))
        {
            data.Tiles[tileRef.Value.GridIndices] = _tileDef[tileRef.Value.Tile.TypeId].ID;
        }

        var doors = EntityQueryEnumerator<DoorComponent, TransformComponent>();
        while (doors.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid == grid.Owner && xform.Anchored)
                data.Doors.Add(_map.TileIndicesFor(grid, grid.Comp, xform.Coordinates));
        }

        // MR. Airlocks and windoors, not shutters or blast doors: the doors a hall is counted by.
        var airlocks = EntityQueryEnumerator<AirlockComponent, TransformComponent>();
        while (airlocks.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid == grid.Owner && xform.Anchored)
                data.Airlocks.Add(_map.TileIndicesFor(grid, grid.Comp, xform.Coordinates));
        }

        return data;
    }

    /// <summary>
    /// MR. Directions in which a tile blocks air (walls, windows, closed doors).
    /// Uses up-to-date airtight data, not the atmos cache: the cache may be empty
    /// before atmos has processed the grid. Cached per calculation.
    /// </summary>
    private bool IsBlocked(GridData grid, Vector2i pos, AtmosDirection dir)
    {
        if (!grid.Blocked.TryGetValue(pos, out var blocked))
        {
            blocked = AtmosDirection.Invalid;
            foreach (var cardinal in Cardinals)
            {
                if (_atmos.IsTileAirBlocked(grid.Grid, pos, cardinal, grid.Grid.Comp))
                    blocked |= cardinal;
            }

            grid.Blocked[pos] = blocked;
        }

        return blocked.IsFlagSet(dir);
    }

    /// <summary>
    /// MR. Splits floor tiles into regions separated by walls, windows and doors.
    /// A region is enclosed if no tile of it touches space.
    /// </summary>
    private List<Region> FindRegions(GridData grid)
    {
        var regions = new List<Region>();
        var visited = new HashSet<Vector2i>();
        var stack = new Stack<Vector2i>();

        foreach (var start in grid.Tiles.Keys)
        {
            if (visited.Contains(start) || IsBoundary(grid, start))
                continue;

            var region = new Region();
            visited.Add(start);
            stack.Push(start);

            while (stack.TryPop(out var pos))
            {
                region.Tiles.Add(pos);

                foreach (var dir in Cardinals)
                {
                    if (IsBlocked(grid, pos, dir))
                        continue;

                    var next = pos + dir.CardinalToIntVec();
                    if (!grid.Tiles.ContainsKey(next))
                    {
                        region.Enclosed = false; // MR. Open to space.
                        continue;
                    }

                    if (visited.Contains(next)
                        || IsBoundary(grid, next)
                        || IsBlocked(grid, next, dir.GetOpposite()))
                        continue;

                    visited.Add(next);
                    stack.Push(next);
                }
            }

            regions.Add(region);
        }

        return regions;
    }

    private bool IsBoundary(GridData grid, Vector2i pos)
    {
        return grid.Doors.Contains(pos) || IsBlocked(grid, pos, AtmosDirection.All);
    }

    /// <summary>
    /// MR. Puts every entity standing directly on the grid (anchored or loose) into the region of its tile.
    /// </summary>
    private void CollectEntities(GridData grid, Dictionary<Vector2i, Region> tileRegion)
    {
        var children = Transform(grid.Grid).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            var xform = Transform(child);
            var pos = _map.TileIndicesFor(grid.Grid, grid.Grid.Comp, xform.Coordinates);
            if (!tileRegion.TryGetValue(pos, out var region))
            {
                // MR. Things on walls (cabinets, signs): rooms look at the walls around them.
                if (!grid.WallEntities.TryGetValue(pos, out var list))
                    grid.WallEntities[pos] = list = new List<EntityUid>();
                list.Add(child);
                continue;
            }

            region.Entities.Add(child);
            if (xform.Anchored)
                region.Anchored.Add(child);
        }
    }

    /// <summary>
    /// MR. Lamps of the grid by tile: wall lamps stand on wall tiles, so rooms look at the tiles around them too.
    /// </summary>
    private void CollectLights(GridData grid)
    {
        var lights = EntityQueryEnumerator<PoweredLightComponent, TransformComponent>();
        while (lights.MoveNext(out var uid, out var light, out var xform))
        {
            if (xform.GridUid != grid.Grid.Owner || !light.CurrentLit)
                continue;

            var pos = _map.TileIndicesFor(grid.Grid, grid.Grid.Comp, xform.Coordinates);
            if (!grid.Lights.TryGetValue(pos, out var list))
                grid.Lights[pos] = list = new List<EntityUid>();
            list.Add(uid);

            // MR. A wall lamp shines to one side (rotation 0: the room is to the south): it lights that room only.
            var facing = xform.LocalRotation.RotateVec(new Vector2(0f, -1f));
            grid.LightFacing[uid] = pos + new Vector2i((int) MathF.Round(facing.X), (int) MathF.Round(facing.Y));
        }
    }

    private sealed class GridData(Entity<MapGridComponent> grid)
    {
        public readonly Entity<MapGridComponent> Grid = grid;
        public readonly Dictionary<Vector2i, string> Tiles = new();
        public readonly HashSet<Vector2i> Doors = new();
        public readonly Dictionary<Vector2i, AtmosDirection> Blocked = new();
        public readonly Dictionary<Vector2i, List<EntityUid>> Lights = new();
        public readonly HashSet<Vector2i> Airlocks = new();
        public readonly Dictionary<EntityUid, Vector2i> LightFacing = new();
        public readonly Dictionary<Vector2i, List<EntityUid>> WallEntities = new();
    }

    private sealed class Region
    {
        public readonly List<Vector2i> Tiles = new();
        public bool Enclosed = true;

        private HashSet<Vector2i>? _tileSet;

        public bool Contains(Vector2i pos)
        {
            _tileSet ??= new HashSet<Vector2i>(Tiles);
            return _tileSet.Contains(pos);
        }

        /// <summary>
        /// MR. Entities on the region's tiles: all of them (for categories) and anchored ones (for strict room types).
        /// </summary>
        public readonly List<EntityUid> Entities = new();
        public readonly List<EntityUid> Anchored = new();

        public readonly MRRoomScoreData Data = new();

        /// <summary>
        /// MR. Index of the recognized category in the config list, -1 if none.
        /// </summary>
        public int Category = -1;

        /// <summary>
        /// MR. Neighbour bonus before the cap.
        /// </summary>
        public float RawBonus;

        /// <summary>
        /// MR. Finished strict room type with the best multiplier, null if none.
        /// </summary>
        public ProtoId<MRRoomTypePrototype>? RoomTypeId;

        /// <summary>
        /// MR. Room type named by a working beacon, even when the room still lacks its equipment (for room tasks).
        /// </summary>
        public ProtoId<MRRoomTypePrototype>? BeaconTypeId;

        /// <summary>
        /// MR. Room types whose equipment is all there (no beacon); one is chosen after all rooms are seen.
        /// </summary>
        public readonly List<MRRoomTypePrototype> TypeCandidates = new();

        /// <summary>
        /// MR. The most complete unfinished room type, for the equipment list of the construction map.
        /// </summary>
        public MRRoomTypePrototype? ClosestType;
    }
}
