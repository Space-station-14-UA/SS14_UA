using System.Linq;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Atmos;
using Content.Shared.Doors.Components;
using Content.Shared.Maps;
using Content.Shared.Station.Components;
using Content.Shared.Whitelist;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Calculates the station construction score ("Great Construction" mode).
/// Every station tile has a price. Tiles in rooms closed by walls get a multiplier,
/// rooms with working profile equipment (bar, workshop...) get another one.
/// </summary>
public sealed partial class MRStationScoreSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private ITileDefinitionManager _tileDef = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private ServerStationSystem _station = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private MRConstructionProgressSystem _progress = default!;

    private static readonly AtmosDirection[] Cardinals =
        [AtmosDirection.North, AtmosDirection.South, AtmosDirection.East, AtmosDirection.West];

    // MR. Cache of "does this prototype match the equipment entry" for one calculation.
    private readonly Dictionary<(string Proto, EntProtoId Wanted), bool> _parentCache = new();

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<MRStationScoreConsoleComponent>(MRStationScoreUiKey.Key,
            subs =>
            {
                subs.Event<BoundUIOpenedEvent>(OnConsoleOpened);
                subs.Event<MRStationScoreRefreshMessage>(OnConsoleRefresh);
                subs.Event<MRConstructionChooseDirectionMessage>(OnChooseDirection);
            });
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextUpdate)
                continue;

            Recalculate((uid, comp));
            UpdateConsoles(uid);
        }
    }

    /// <summary>
    /// MR. Current score of a station, or 0 if it has no score.
    /// </summary>
    public float GetScore(EntityUid station)
    {
        return TryComp<MRStationScoreComponent>(station, out var comp) ? comp.Score : 0f;
    }

    /// <summary>
    /// MR. Admin testing: replace the calculated score (null returns to the real one) and recalculate.
    /// </summary>
    public void SetAdminOverride(Entity<MRStationScoreComponent> ent, float? score)
    {
        ent.Comp.AdminOverride = score;
        Recalculate(ent);
        RefreshConsoles(ent);
    }

    #region Console

    private void OnChooseDirection(Entity<MRStationScoreConsoleComponent> ent, ref MRConstructionChooseDirectionMessage args)
    {
        if (_station.GetOwningStation(ent) is not { } station)
            return;

        if (_progress.TryChooseDirection(station, args.Actor, ent, args.Direction))
            RefreshConsoles(station);
    }

    private void OnConsoleOpened(Entity<MRStationScoreConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateConsole(ent);
    }

    private void OnConsoleRefresh(Entity<MRStationScoreConsoleComponent> ent, ref MRStationScoreRefreshMessage args)
    {
        if (_station.GetOwningStation(ent) is { } station
            && TryComp<MRStationScoreComponent>(station, out var comp)
            && _timing.CurTime >= comp.NextManualRefresh)
        {
            Recalculate((station, comp));
            comp.NextManualRefresh = _timing.CurTime + _proto.Index(comp.Config).ManualRefreshCooldown;
            UpdateConsoles(station);
            return;
        }

        UpdateConsole(ent);
    }

    /// <summary>
    /// MR. Sends the current state to all open terminals of the station.
    /// </summary>
    public void RefreshConsoles(EntityUid station)
    {
        UpdateConsoles(station);
    }

    private void UpdateConsoles(EntityUid station)
    {
        var query = EntityQueryEnumerator<MRStationScoreConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_station.GetOwningStation(uid) == station)
                UpdateConsole((uid, comp));
        }
    }

    private void UpdateConsole(Entity<MRStationScoreConsoleComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, MRStationScoreUiKey.Key))
            return;

        MRStationScoreBoundUserInterfaceState state;
        if (_station.GetOwningStation(ent) is { } station
            && TryComp<MRStationScoreComponent>(station, out var comp))
        {
            if (comp.LastResult == null)
                Recalculate((station, comp));

            state = comp.LastResult!;
            var ev = new MRStationScoreUiStateEvent(state);
            RaiseLocalEvent(station, ref ev);
        }
        else
        {
            state = new MRStationScoreBoundUserInterfaceState { HasStation = false };
        }

        _ui.SetUiState(ent.Owner, MRStationScoreUiKey.Key, state);
    }

    #endregion

    #region Calculation

    /// <summary>
    /// MR. Recalculates the score of a station now.
    /// </summary>
    public void Recalculate(Entity<MRStationScoreComponent> ent)
    {
        var config = _proto.Index(ent.Comp.Config);
        ent.Comp.NextUpdate = _timing.CurTime + config.UpdateInterval;
        _parentCache.Clear();

        var result = new MRStationScoreBoundUserInterfaceState
        {
            HasStation = true,
            EnclosedMultiplier = config.EnclosedMultiplier,
            CalculatedAt = _timing.CurTime,
        };

        var grids = new List<GridData>();
        if (TryComp<StationDataComponent>(ent, out var data))
        {
            foreach (var gridUid in data.Grids)
            {
                if (TryComp<MapGridComponent>(gridUid, out var gridComp))
                    grids.Add(CollectGrid((gridUid, gridComp)));
            }
        }

        // MR. Anti-spam: count tiles of each type over the whole station.
        var typeCounts = new Dictionary<string, int>();
        foreach (var grid in grids)
        {
            foreach (var type in grid.Tiles.Values)
                typeCounts[type] = typeCounts.GetValueOrDefault(type) + 1;
        }

        var typeValue = new Dictionary<string, float>();
        foreach (var (type, count) in typeCounts)
        {
            var price = config.TilePrices.TryGetValue(type, out var p) ? p : config.DefaultTilePrice;
            var effective = count <= config.TileSoftCap
                ? count
                : config.TileSoftCap + (count - config.TileSoftCap) * config.OverflowFactor;
            typeValue[type] = price * effective / count;
        }

        var roomTypes = config.RoomTypes.Select(id => _proto.Index(id)).ToList();
        var total = 0f;

        foreach (var grid in grids)
        {
            result.TileCount += grid.Tiles.Count;
            var inRoom = new HashSet<Vector2i>();

            foreach (var region in FindRegions(grid))
            {
                inRoom.UnionWith(region.Tiles);

                var multiplier = 1f;
                var room = new MRRoomScoreData { Tiles = region.Tiles.Count };

                if (region.Enclosed)
                {
                    multiplier = config.EnclosedMultiplier;
                    result.EnclosedTileCount += region.Tiles.Count;
                    EvaluateRoomTypes(ent, grid, region, roomTypes, room);
                }

                var score = 0f;
                foreach (var pos in region.Tiles)
                    score += typeValue[grid.Tiles[pos]];

                score *= multiplier * room.Multiplier;
                room.Score = score;
                total += score;

                if (region.Enclosed)
                    result.Rooms.Add(room);
            }

            // MR. Walls, windows and doors: plain tile price, no multipliers.
            foreach (var (pos, type) in grid.Tiles)
            {
                if (!inRoom.Contains(pos))
                    total += typeValue[type];
            }
        }

        if (ent.Comp.AdminOverride is { } adminScore)
            total = adminScore;

        result.Score = total;
        result.Rooms.Sort((a, b) => b.Score.CompareTo(a.Score));

        ent.Comp.Score = total;
        ent.Comp.LastResult = result;

        var ev = new MRStationScoreCalculatedEvent(total);
        RaiseLocalEvent(ent, ref ev);
    }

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

    private void EvaluateRoomTypes(EntityUid station, GridData grid, Region region, List<MRRoomTypePrototype> roomTypes, MRRoomScoreData room)
    {
        if (roomTypes.Count == 0)
            return;

        var entities = new List<EntityUid>();
        foreach (var pos in region.Tiles)
        {
            var anchored = _map.GetAnchoredEntitiesEnumerator(grid.Grid, grid.Grid.Comp, pos);
            while (anchored.MoveNext(out var uid))
            {
                entities.Add(uid.Value);
            }
        }

        var bestClosest = 0;
        foreach (var type in roomTypes)
        {
            var missing = new List<MRMissingEquipmentData>();
            var satisfied = 0;

            foreach (var entry in type.Equipment)
            {
                var found = 0;
                var unpowered = 0;
                foreach (var uid in entities)
                {
                    if (!Matches(uid, entry))
                        continue;

                    found++;
                    if (entry.RequirePower
                        && TryComp<ApcPowerReceiverComponent>(uid, out var power)
                        && !power.Powered)
                        unpowered++;
                }

                if (found - unpowered >= entry.Count)
                {
                    satisfied++;
                    continue;
                }

                missing.Add(new MRMissingEquipmentData
                {
                    Name = entry.Name,
                    Needed = entry.Count,
                    Found = found,
                    Unpowered = unpowered,
                });
            }

            var tooSmall = region.Tiles.Count < type.MinTiles;
            if (missing.Count == 0 && !tooSmall)
            {
                // MR. Room tasks of the chosen directions get their direction factor on top.
                var multiplier = type.Multiplier * _progress.GetRoomFactor(station, type.ID);
                if (multiplier > room.Multiplier)
                {
                    room.Multiplier = multiplier;
                    room.RoomType = type.Name;
                }

                continue;
            }

            // MR. Remember the most complete unfinished room type as a hint for the terminal.
            if (satisfied > bestClosest || satisfied > 0 && room.ClosestRoomType == null)
            {
                bestClosest = satisfied;
                room.ClosestRoomType = type.Name;
                room.Missing = missing;
            }
        }

        // MR. A finished room type needs no hint.
        if (room.RoomType != null)
        {
            room.ClosestRoomType = null;
            room.Missing = new();
        }
    }

    private bool Matches(EntityUid uid, MRRoomEquipmentEntry entry)
    {
        if (entry.Whitelist != null && _whitelist.IsValid(entry.Whitelist, uid))
            return true;

        if (entry.Prototypes.Count == 0 || MetaData(uid).EntityPrototype is not { } proto)
            return false;

        foreach (var wanted in entry.Prototypes)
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

    private sealed class GridData(Entity<MapGridComponent> grid)
    {
        public readonly Entity<MapGridComponent> Grid = grid;
        public readonly Dictionary<Vector2i, string> Tiles = new();
        public readonly HashSet<Vector2i> Doors = new();
        public readonly Dictionary<Vector2i, AtmosDirection> Blocked = new();
    }

    private sealed class Region
    {
        public readonly List<Vector2i> Tiles = new();
        public bool Enclosed = true;
    }

    #endregion
}
