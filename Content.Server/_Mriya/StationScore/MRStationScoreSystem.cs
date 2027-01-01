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
    [Dependency] private IChatManager _chatManager = default!;

    private static readonly AtmosDirection[] Cardinals =
        [AtmosDirection.North, AtmosDirection.South, AtmosDirection.East, AtmosDirection.West];

    // MR. Cache of "does this prototype match the equipment entry" for one calculation.
    private readonly Dictionary<(string Proto, EntProtoId Wanted), bool> _parentCache = new();
    private Dictionary<string, List<(List<MRRoomEquipmentEntry>, int)>>? _beaconRequirements;

    // MR. Room categories: item prototype -> (category, item) it is listed as, and the same for
    // entity prototypes with their parents. Rebuilt for every calculation.
    private readonly Dictionary<string, List<(int Category, int Item)>> _categoryItemIndex = new();
    private readonly Dictionary<string, List<(int Category, int Item)>> _categoryMatchCache = new();
    private readonly Dictionary<(int, int), float> _pairBonus = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PrototypesReloadedEventArgs>(_ => _beaconRequirements = null);

        Subs.BuiEvents<MRStationScoreConsoleComponent>(MRStationScoreUiKey.Key,
            subs =>
            {
                subs.Event<BoundUIOpenedEvent>(OnConsoleOpened);
                subs.Event<MRStationScoreRefreshMessage>(OnConsoleRefresh);
                subs.Event<MRConstructionChooseDirectionMessage>(OnChooseDirection);
                subs.Event<MRConstructionClaimRewardMessage>(OnClaimReward);
                subs.Event<MRConstructionPickOptionMessage>(OnPickOption);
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
    /// MR. A grid of the station counts for the score unless the config ignores it (trading outpost, cargo shuttle).
    /// </summary>
    public bool IsScoredGrid(MRStationScoreConfigPrototype config, EntityUid grid)
    {
        return config.IgnoreGrids == null || !_whitelist.IsWhitelistPass(config.IgnoreGrids, grid);
    }

    public bool IsScoredGrid(EntityUid station, EntityUid grid)
    {
        return !TryComp<MRStationScoreComponent>(station, out var score)
               || IsScoredGrid(_proto.Index(score.Config), grid);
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
            RecalculateAndRefresh(station);
    }

    private void OnClaimReward(Entity<MRStationScoreConsoleComponent> ent, ref MRConstructionClaimRewardMessage args)
    {
        if (_station.GetOwningStation(ent) is { } station
            && _progress.TryClaimRewards(station, args.Actor, ent))
            RecalculateAndRefresh(station);
    }

    private void OnPickOption(Entity<MRStationScoreConsoleComponent> ent, ref MRConstructionPickOptionMessage args)
    {
        if (_station.GetOwningStation(ent) is { } station
            && _progress.TryPickOption(station, args.Actor, ent, args.Option))
            RecalculateAndRefresh(station);
    }

    /// <summary>
    /// MR. After any console button the score and tasks are recalculated at once, so the crew sees the result without pressing «Перерахувати».
    /// </summary>
    private void RecalculateAndRefresh(EntityUid station)
    {
        if (TryComp<MRStationScoreComponent>(station, out var comp))
            Recalculate((station, comp));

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
            MinCompleteness = config.MinCompleteness,
            MinPurity = config.MinPurity,
            CategoryMinTiles = config.CategoryMinTiles,
            AdjacencyMinCompleteness = config.AdjacencyMinCompleteness,
            MaxAdjacencyBonus = config.MaxAdjacencyBonus,
            AirBonus = config.AirBonus,
            MaxDecorBonus = config.MaxDecorBonus,
            BrightBonus = config.BrightBonus,
            BrightFactor = config.BrightFactor,
        };

        var grids = new List<GridData>();
        if (TryComp<StationDataComponent>(ent, out var data))
        {
            foreach (var gridUid in data.Grids)
            {
                if (!IsScoredGrid(config, gridUid))
                    continue;

                if (TryComp<MapGridComponent>(gridUid, out var gridComp))
                    grids.Add(CollectGrid((gridUid, gridComp)));
            }
        }

        float Price(string type) => config.TilePrices.TryGetValue(type, out var p) ? p : config.DefaultTilePrice;

        var roomTypes = config.RoomTypes.Select(id => _proto.Index(id)).ToList();
        var aliases = BuildBeaconAliases(roomTypes);
        var categories = config.Categories.Select(id => _proto.Index(id)).ToList();
        BuildCategoryIndex(config, categories);
        var total = 0f;
        var enclosedTiles = new Dictionary<string, int>();
        var enclosedNow = new Dictionary<EntityUid, HashSet<Vector2i>>();
        var snapshots = new List<MRRoomSnapshot>();

        foreach (var grid in grids)
        {
            result.TileCount += grid.Tiles.Count;
            var regions = FindRegions(grid);
            var tileRegion = new Dictionary<Vector2i, Region>();
            foreach (var region in regions)
            {
                foreach (var pos in region.Tiles)
                    tileRegion[pos] = region;
            }

            CollectEntities(grid, tileRegion);
            CollectLights(grid);

            foreach (var region in regions)
            {
                if (!region.Enclosed)
                    continue;

                result.EnclosedTileCount += region.Tiles.Count;
                if (!EvaluateBeacons(ent, grid, region, roomTypes, aliases))
                    EvaluateRoomTypes(ent, region, roomTypes, region.Data);
                // MR. Same power check as the room types: a powered machine or a working lamp in the room
                // or on its walls (power storage rooms have no machines that take power).
                // ClassifyRoom below may also mark it powered by any powered thing inside.
                region.Data.Powered = HasPower(grid, region);
                ClassifyRoom(region, categories, config);
                EvaluateUpkeep(grid, region, config);
            }

            // MR. Neighbours need all rooms of the grid classified first.
            ApplyAdjacency(grid, tileRegion, regions, categories, config);
            ApplyComplexes(ent, grid, tileRegion);

            foreach (var region in regions)
            {
                var room = region.Data;
                room.Tiles = region.Tiles.Count;
                room.Center = region.Tiles.Count == 0 ? Vector2i.Zero : region.Tiles[region.Tiles.Count / 2];
                room.RoomTypeId = region.RoomTypeId;

                // MR. An area open to space is not a room: its tiles are worth almost nothing.
                var multiplier = config.OpenFactor;
                if (region.Enclosed)
                {
                    multiplier = config.EnclosedMultiplier;
                    var penalty = MathF.Min(config.MaxTotalPenalty,
                        room.TrashPenalty + room.PuddlePenalty + room.DarkPenalty);
                    room.Multiplier = MathF.Max(room.TypeMultiplier, room.CategoryMultiplier)
                                      * config.RoomMultiplierScale
                                      * (1f + room.AdjacencyBonus)
                                      * (1f + room.ComplexBonus)
                                      * (1f + room.DecorBonus)
                                      * (1f + room.AirBonus)
                                      * (1f + room.LightBonus)
                                      * (1f - penalty);
                }

                var score = 0f;
                foreach (var pos in region.Tiles)
                    score += Price(grid.Tiles[pos]);

                // MR. Tiles of a room above the biggest size (25 x 25) count only partly.
                var count = region.Tiles.Count;
                if (region.Enclosed && count > config.MaxRoomTiles)
                    score *= (config.MaxRoomTiles + (count - config.MaxRoomTiles) * config.OversizeFactor) / count;

                score *= multiplier * room.Multiplier;
                room.Score = score;
                total += score;

                if (!region.Enclosed)
                    continue;

                result.Rooms.Add(room);
                result.TrashCount += room.TrashCount;
                result.PuddleCount += room.PuddleCount;
                FillRoomFacts(ent.Comp, config, grid, region, enclosedNow);
                if (region.BeaconTypeId is { } beaconType)
                {
                    var snapshot = new MRRoomSnapshot { RoomType = beaconType, Lights = room.Lights };
                    snapshot.Entities.AddRange(region.Entities);
                    snapshots.Add(snapshot);
                }

                foreach (var pos in region.Tiles)
                {
                    var type = grid.Tiles[pos];
                    enclosedTiles[type] = enclosedTiles.GetValueOrDefault(type) + 1;
                }
            }

            // MR. Walls, windows and doors: plain tile price, no multipliers.
            foreach (var (pos, type) in grid.Tiles)
            {
                if (!tileRegion.ContainsKey(pos))
                    total += Price(type);
            }
        }

        // MR. Passive bonuses of the chosen direction (MRPassiveBonusSystem).
        var bonus = new MRStationScoreBonusEvent(enclosedTiles, result.Rooms, grids.Select(g => g.Grid.Owner).ToHashSet());
        RaiseLocalEvent(ent, ref bonus);
        total += bonus.Bonus;
        result.PassiveBonus = bonus.Bonus;
        result.PassiveBonuses = bonus.Lines;

        // MR. Count from the station as it was at round start (DESIGN.md 4.1): a constant from the config,
        // or measured in the round. Breaking what the station had at start can take the score below zero.
        ent.Comp.RawScore = total;
        if (config.SubtractStartScore)
        {
            ent.Comp.StartScoreAt ??= _timing.CurTime + config.StartScoreDelay;
            if (ent.Comp.StartEnclosed == null && _timing.CurTime >= ent.Comp.StartScoreAt)
            {
                ent.Comp.StartScore = config.StartScore ?? total;
                ent.Comp.StartTrash = result.TrashCount;
                ent.Comp.StartEnclosed = enclosedNow;
                var gridNames = string.Join(", ", grids.Select(g => $"{ToPrettyString(g.Grid.Owner)} ({g.Tiles.Count})"));
                Log.Info($"{ToPrettyString(ent)}: station value now {MathF.Round(total)}, starting value {MathF.Round(ent.Comp.StartScore.Value)} is subtracted from the score. Grids: {gridNames}");

                // MR. The constant no longer matches the station (map, prices or something else changed): tell admins.
                if (config.StartScore is { } constant
                    && constant > 0
                    && MathF.Abs(total - constant) > constant * config.StartScoreWarning)
                {
                    _chatManager.SendAdminAlert(Loc.GetString("mr-station-score-start-mismatch",
                        ("value", MRNumberFormat.Format(total)),
                        ("constant", MRNumberFormat.Format(constant)),
                        ("grids", gridNames)));
                }
            }

            result.StartScore = ent.Comp.StartScore ?? config.StartScore ?? total;
            result.StartTrash = ent.Comp.StartTrash;
            if (ent.Comp.StartScore is { } start)
                total = config.AllowNegative ? total - start : MathF.Max(0f, total - start);
            else
                total = 0f;
        }

        if (ent.Comp.AdminOverride is { } adminScore)
            total = adminScore;

        result.Score = total;
        result.Rooms.Sort((a, b) => b.Score.CompareTo(a.Score));

        ent.Comp.Score = total;
        ent.Comp.LastResult = result;
        ent.Comp.RoomSnapshots = snapshots;

        var ev = new MRStationScoreCalculatedEvent(total);
        RaiseLocalEvent(ent, ref ev);
    }

    /// <summary>
    /// MR. Facts for hint tasks: is there a door, how many tiles are new since round start.
    /// </summary>
    private static void FillRoomFacts(MRStationScoreComponent comp,
        MRStationScoreConfigPrototype config,
        GridData grid,
        Region region,
        Dictionary<EntityUid, HashSet<Vector2i>> enclosedNow)
    {
        var room = region.Data;
        var gridUid = grid.Grid.Owner;
        if (!enclosedNow.TryGetValue(gridUid, out var now))
            enclosedNow[gridUid] = now = new HashSet<Vector2i>();

        HashSet<Vector2i>? start = null;
        comp.StartEnclosed?.TryGetValue(gridUid, out start);

        room.HasDoor = false;
        room.NewTiles = 0;
        foreach (var pos in region.Tiles)
        {
            now.Add(pos);

            // MR. Before the starting value is taken nothing is new; without a start value everything is.
            if (!config.SubtractStartScore || comp.StartEnclosed != null && (start == null || !start.Contains(pos)))
                room.NewTiles++;

            if (room.HasDoor)
                continue;

            foreach (var dir in Cardinals)
            {
                if (grid.Doors.Contains(pos + dir.CardinalToIntVec()))
                {
                    room.HasDoor = true;
                    break;
                }
            }
        }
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
                continue;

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
        }
    }

    /// <summary>
    /// MR. Fill bonus (varied things per tile) and penalties for trash, puddles and too little light.
    /// </summary>
    private void EvaluateUpkeep(GridData grid, Region region, MRStationScoreConfigPrototype config)
    {
        var room = region.Data;
        var tiles = region.Tiles.Count;
        var trash = 0;
        var puddles = 0;
        var decor = new Dictionary<string, int>();

        foreach (var uid in region.Entities)
        {
            if (HasComp<PuddleComponent>(uid))
            {
                puddles++;
                continue;
            }

            if (_whitelist.IsWhitelistPass(config.TrashWhitelist, uid))
            {
                trash++;
                continue;
            }

            if (!_whitelist.IsWhitelistPass(config.DecorWhitelist, uid)
                || MetaData(uid).EntityPrototype?.ID is not { } proto)
                continue;

            decor[proto] = decor.GetValueOrDefault(proto) + 1;
        }

        var things = decor.Values.Sum(n => Math.Min(n, config.DecorPerPrototype));
        room.DecorThings = things;
        room.DecorNeeded = (int) MathF.Ceiling(tiles * config.DecorFullDensity);
        if (config.DecorFullDensity > 0)
            room.DecorBonus = config.MaxDecorBonus * MathF.Min(1f, things / (float) tiles / config.DecorFullDensity);

        room.TrashCount = trash;
        room.PuddleCount = puddles;
        room.TrashPenalty = MathF.Min(config.MaxTrashPenalty, trash * config.TrashPenalty);
        room.PuddlePenalty = MathF.Min(config.MaxPuddlePenalty, puddles * config.PuddlePenalty);

        EvaluateAir(grid, region, config);

        room.Lights = CountLights(grid, region);
        room.LightBonus = 0f;
        room.MaxTiles = config.MaxRoomTiles;
        room.Oversize = tiles > config.MaxRoomTiles;
        if (config.TilesPerLight > 0)
        {
            var needed = (int) MathF.Ceiling(tiles / (float) config.TilesPerLight);
            room.LightsNeeded = needed;
            room.DarkPenalty = config.MaxDarkPenalty * (1f - MathF.Min(1f, room.Lights / (float) needed));

            // MR. A bright room: plenty of lamps give a small bonus.
            if (room.Lights >= needed * config.BrightFactor)
                room.LightBonus = config.BrightBonus;
        }
    }

    /// <summary>
    /// MR. Breathable air (DESIGN.md 4, stage 2): the share of tiles with good air gives the room its bonus.
    /// </summary>
    private void EvaluateAir(GridData grid, Region region, MRStationScoreConfigPrototype config)
    {
        var room = region.Data;
        room.AirTiles = 0;
        room.AirBonus = 0f;
        if (config.AirBonus <= 0f || region.Tiles.Count == 0)
            return;

        foreach (var pos in region.Tiles)
        {
            if (IsBreathable(_atmos.GetTileMixture(grid.Grid.Owner, null, pos), config))
                room.AirTiles++;
        }

        room.AirBonus = config.AirBonus * room.AirTiles / region.Tiles.Count;
    }

    public static bool IsBreathable(GasMixture? air, MRStationScoreConfigPrototype config)
    {
        if (air == null)
            return false;

        var pressure = air.Pressure;
        var moles = air.TotalMoles;
        if (moles <= 0f
            || pressure < config.AirMinPressure
            || pressure > config.AirMaxPressure
            || air.Temperature < config.AirMinTemperature
            || air.Temperature > config.AirMaxTemperature)
            return false;

        if (air.GetMoles(Gas.Oxygen) / moles * pressure < config.AirMinOxygen)
            return false;

        foreach (var (gas, max) in config.AirMaxGases)
        {
            if (air.GetMoles(gas) / moles * pressure > max)
                return false;
        }

        return true;
    }

    private static void AddLights(GridData grid, Vector2i pos, HashSet<EntityUid> lit)
    {
        if (grid.Lights.TryGetValue(pos, out var list))
            lit.UnionWith(list);
    }

    private void EvaluateRoomTypes(EntityUid station, Region region, List<MRRoomTypePrototype> roomTypes, MRRoomScoreData room)
    {
        if (roomTypes.Count == 0)
            return;


        var bestClosest = 0;
        foreach (var type in roomTypes)
        {
            // MR. A type without equipment is given only by a beacon.
            if (type.Equipment.Count == 0)
                continue;

            var missing = new List<MRMissingEquipmentData>();
            var satisfied = 0;

            foreach (var entry in type.Equipment)
            {
                var found = 0;
                var unpowered = 0;
                foreach (var uid in entry.RequireAnchored ? region.Anchored : region.Entities)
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

            // MR. Everything is there but the room is too small: say so on the terminal.
            if (missing.Count == 0 && tooSmall && room.TooSmallType == null)
            {
                room.TooSmallType = type.Name;
                room.TooSmallMin = type.MinTiles;
            }

            if (missing.Count == 0 && !tooSmall)
            {
                // MR. Room tasks of the chosen directions get their direction factor on top.
                var multiplier = type.Multiplier * _progress.GetRoomFactor(station, type.ID);
                if (multiplier > room.TypeMultiplier)
                {
                    room.TypeMultiplier = multiplier;
                    room.RoomType = type.Name;
                    region.RoomTypeId = type.ID;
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
            room.TypeSource = MRRoomTypeSource.Equipment;
            room.ClosestRoomType = null;
            room.Missing = new();
        }
    }

    #region Beacons

    /// <summary>
    /// MR. Normalized beacon aliases of every room type (its own name included), DESIGN.md 4.3.
    /// </summary>
    private List<(string Alias, MRRoomTypePrototype Type)> BuildBeaconAliases(List<MRRoomTypePrototype> roomTypes)
    {
        var aliases = new List<(string, MRRoomTypePrototype)>();
        foreach (var type in roomTypes)
        {
            aliases.Add((NormalizeBeacon(Loc.GetString(type.Name)), type));
            foreach (var alias in type.BeaconAliases)
            {
                aliases.Add((NormalizeBeacon(alias), type));
            }
        }

        return aliases;
    }

    /// <summary>
    /// MR. Lower case, apostrophes unified, everything that is not a letter or digit becomes one space.
    /// </summary>
    public static string NormalizeBeacon(string text)
    {
        var builder = new StringBuilder(text.Length);
        var space = true;
        foreach (var raw in text.ToLowerInvariant())
        {
            var c = raw is '’' or 'ʼ' or '`' or '‘' ? '\'' : raw;
            if (char.IsLetterOrDigit(c) || c == '\'')
            {
                builder.Append(c);
                space = false;
            }
            else if (!space)
            {
                builder.Append(' ');
                space = true;
            }
        }

        return builder.ToString().Trim();
    }

    /// <summary>
    /// MR. Room type named by a beacon text: an exact alias first, then the longest alias found as whole words.
    /// Null if nothing matches or two types match equally well.
    /// </summary>
    public static MRRoomTypePrototype? MatchBeacon(string text, List<(string Alias, MRRoomTypePrototype Type)> aliases)
    {
        var normalized = NormalizeBeacon(text);
        if (normalized.Length == 0)
            return null;

        MRRoomTypePrototype? exact = null;
        foreach (var (alias, type) in aliases)
        {
            if (alias != normalized)
                continue;

            if (exact != null && exact != type)
                return null;

            exact = type;
        }

        if (exact != null)
            return exact;

        var padded = $" {normalized} ";
        MRRoomTypePrototype? best = null;
        var bestLength = 0;
        var ambiguous = false;
        foreach (var (alias, type) in aliases)
        {
            if (alias.Length == 0 || alias.Length < bestLength || !padded.Contains($" {alias} "))
                continue;

            if (alias.Length > bestLength)
            {
                best = type;
                bestLength = alias.Length;
                ambiguous = false;
            }
            else if (best != type)
            {
                ambiguous = true;
            }
        }

        return ambiguous ? null : best;
    }

    /// <summary>
    /// MR. A station beacon in the room names its type, whatever the equipment (DESIGN.md 4.3).
    /// Still required: the beacon is anchored, the room has enough tiles and power if the type needs it.
    /// Different types in one room count none. Returns false when no beacon gave a type.
    /// </summary>
    private bool EvaluateBeacons(EntityUid station,
        GridData grid,
        Region region,
        List<MRRoomTypePrototype> roomTypes,
        List<(string Alias, MRRoomTypePrototype Type)> aliases)
    {
        var room = region.Data;
        var found = new HashSet<MRRoomTypePrototype>();
        string? unknown = null;
        string? loose = null;
        foreach (var uid in region.Entities)
        {
            if (!TryComp<NavMapBeaconComponent>(uid, out var beacon))
                continue;

            var text = beacon.Text
                       ?? (beacon.DefaultText is { } locId ? Loc.GetString(locId) : MetaData(uid).EntityName);
            if (!Transform(uid).Anchored)
            {
                loose = text;
                continue;
            }

            if (MatchBeacon(text, aliases) is { } type)
                found.Add(type);
            else
                unknown = text;
        }

        if (found.Count == 0)
        {
            if (unknown != null)
                SetBeaconProblem(room, "mr-station-score-beacon-unknown", unknown);
            else if (loose != null)
                SetBeaconProblem(room, "mr-station-score-beacon-loose", loose);
            return false;
        }

        if (found.Count > 1)
        {
            SetBeaconProblem(room, "mr-station-score-beacon-conflict",
                string.Join(", ", found.Select(t => Loc.GetString(t.Name))));
            return false;
        }

        var match = found.First();
        if (region.Tiles.Count < match.MinTiles)
        {
            SetBeaconProblem(room, "mr-station-score-beacon-small", Loc.GetString(match.Name));
            room.BeaconMinTiles = match.MinTiles;
            return false;
        }

        if (match.RequirePower && !HasPower(grid, region))
        {
            SetBeaconProblem(room, "mr-station-score-beacon-power", Loc.GetString(match.Name));
            return false;
        }

        // MR. The beacon names the room for tasks, but the bonus needs the room's equipment too.
        region.BeaconTypeId = match.ID;
        if (FindMissingEquipment(grid, region, match) is { } missing)
        {
            SetBeaconProblem(room, "mr-station-score-beacon-equipment", Loc.GetString(match.Name));
            room.BeaconMissing = missing;
            return false;
        }

        room.TypeMultiplier = match.Multiplier * _progress.GetRoomFactor(station, match.ID);
        room.RoomType = match.Name;
        room.TypeSource = MRRoomTypeSource.Beacon;
        room.BeaconText = Loc.GetString(match.Name);
        region.RoomTypeId = match.ID;
        return true;
    }

    /// <summary>
    /// MR. Lamps inside the room or on its walls.
    /// </summary>
    private int CountLights(GridData grid, Region region)
    {
        var lit = new HashSet<EntityUid>();
        foreach (var pos in region.Tiles)
        {
            AddLights(grid, pos, lit);
            foreach (var dir in Cardinals)
            {
                var next = pos + dir.CardinalToIntVec();
                if (!region.Contains(next))
                    AddLights(grid, next, lit);
            }
        }

        return lit.Count;
    }

    /// <summary>
    /// MR. Equipment sets a beacon room needs for its bonus: the sets of the room tasks of rewards
    /// (any one of them is enough), or, if no task names this room type, the type's own equipment list.
    /// An empty result means the beacon alone is enough (standard station rooms: bridge, brig...).
    /// </summary>
    private List<(List<MRRoomEquipmentEntry> Equipment, int Lights)> GetBeaconRequirements(MRRoomTypePrototype type)
    {
        if (_beaconRequirements == null)
        {
            _beaconRequirements = new Dictionary<string, List<(List<MRRoomEquipmentEntry>, int)>>();
            var tasks = _proto.EnumeratePrototypes<MRConstructionRewardPrototype>().SelectMany(r => r.Tasks)
                .Concat(_proto.EnumeratePrototypes<MRConstructionDirectionPrototype>().SelectMany(d => d.Tasks))
                .Concat(_proto.EnumeratePrototypes<MRConstructionDirectionPrototype>()
                    .SelectMany(d => d.Milestones).SelectMany(m => m.Tasks))
                .Concat(_proto.EnumeratePrototypes<MRConstructionProgressionPrototype>()
                    .SelectMany(p => p.Milestones).SelectMany(m => m.Tasks));
            foreach (var condition in tasks.SelectMany(t => t.Conditions).OfType<MRHintRoomCondition>())
            {
                if (condition.Equipment.Count == 0 && condition.Lights <= 0)
                    continue;

                if (!_beaconRequirements.TryGetValue(condition.RoomType.Id, out var sets))
                    _beaconRequirements[condition.RoomType.Id] = sets = new();

                sets.Add((condition.Equipment, condition.Lights));
            }
        }

        if (_beaconRequirements.TryGetValue(type.ID, out var found))
            return found;

        return type.Equipment.Count > 0
            ? [(type.Equipment, 0)]
            : [];
    }

    /// <summary>
    /// MR. What the beacon room still lacks for the closest equipment set, or null if one set is complete.
    /// </summary>
    private string? FindMissingEquipment(GridData grid, Region region, MRRoomTypePrototype type)
    {
        var sets = GetBeaconRequirements(type);
        if (sets.Count == 0)
            return null;

        var lights = -1;
        string? closest = null;
        var closestCount = int.MaxValue;
        foreach (var (equipment, neededLights) in sets)
        {
            var missing = new List<string>();
            foreach (var entry in equipment)
            {
                var have = CountEquipment(region.Entities, entry);
                if (have < entry.Count)
                    missing.Add(Loc.GetString("mr-station-score-beacon-missing-item",
                        ("name", Loc.GetString(entry.Name)), ("have", have), ("need", entry.Count)));
            }

            if (neededLights > 0)
            {
                if (lights < 0)
                    lights = CountLights(grid, region);

                if (lights < neededLights)
                    missing.Add(Loc.GetString("mr-station-score-beacon-missing-lights",
                        ("have", lights), ("need", neededLights)));
            }

            if (missing.Count == 0)
                return null;

            if (missing.Count < closestCount)
            {
                closestCount = missing.Count;
                closest = string.Join(", ", missing);
            }
        }

        return closest;
    }

    private static void SetBeaconProblem(MRRoomScoreData room, string problem, string text)
    {
        room.BeaconProblem = problem;
        room.BeaconText = text;
    }

    /// <summary>
    /// MR. The room has power: a powered machine in it or a working lamp in it or on its walls.
    /// </summary>
    private bool HasPower(GridData grid, Region region)
    {
        foreach (var uid in region.Entities)
        {
            if (TryComp<ApcPowerReceiverComponent>(uid, out var power) && power.NeedsPower && power.Powered)
                return true;
        }

        foreach (var pos in region.Tiles)
        {
            if (grid.Lights.ContainsKey(pos))
                return true;

            foreach (var dir in Cardinals)
            {
                if (grid.Lights.ContainsKey(pos + dir.CardinalToIntVec()))
                    return true;
            }
        }

        return false;
    }

    #endregion

    #region Room categories

    private void BuildCategoryIndex(MRStationScoreConfigPrototype config, List<MRRoomCategoryPrototype> categories)
    {
        _categoryItemIndex.Clear();
        _categoryMatchCache.Clear();
        _pairBonus.Clear();

        for (var c = 0; c < categories.Count; c++)
        {
            for (var i = 0; i < categories[c].Items.Count; i++)
            {
                var id = categories[c].Items[i].Prototype.Id;
                if (!_categoryItemIndex.TryGetValue(id, out var list))
                    _categoryItemIndex[id] = list = new();

                list.Add((c, i));
            }
        }

        foreach (var pair in config.AdjacencyPairs)
        {
            var a = categories.FindIndex(c => c.ID == pair.A.Id);
            var b = categories.FindIndex(c => c.ID == pair.B.Id);
            if (a < 0 || b < 0 || !config.AdjacencyBonus.TryGetValue(pair.Evidence, out var bonus))
                continue;

            _pairBonus[(a, b)] = bonus;
            _pairBonus[(b, a)] = bonus;
        }
    }

    /// <summary>
    /// MR. Category items an entity counts as: its prototype or any of its parents is listed, like in <see cref="Matches"/>.
    /// </summary>
    private List<(int Category, int Item)>? GetCategoryMatches(EntityUid uid)
    {
        if (MetaData(uid).EntityPrototype is not { } proto)
            return null;

        if (_categoryMatchCache.TryGetValue(proto.ID, out var matches))
            return matches;

        matches = new();
        foreach (var (id, _) in _proto.EnumerateAllParents<EntityPrototype>(proto.ID, includeSelf: true))
        {
            if (!_categoryItemIndex.TryGetValue(id, out var items))
                continue;

            foreach (var item in items)
            {
                if (!matches.Contains(item))
                    matches.Add(item);
            }
        }

        _categoryMatchCache[proto.ID] = matches;
        return matches;
    }

    /// <summary>
    /// MR. Recognizes a room by its content. For every category: completeness = part of the category
    /// weight the room has (each item counts up to its cap, machines only when powered);
    /// purity = part of the dominant category in the weight of all categories in the room.
    /// </summary>
    private void ClassifyRoom(Region region, List<MRRoomCategoryPrototype> categories, MRStationScoreConfigPrototype config)
    {
        var room = region.Data;
        if (categories.Count == 0)
            return;

        var found = new int[categories.Count][];
        var unpowered = new int[categories.Count][];
        for (var c = 0; c < categories.Count; c++)
        {
            found[c] = new int[categories[c].Items.Count];
            unpowered[c] = new int[categories[c].Items.Count];
        }

        foreach (var uid in region.Entities)
        {
            var off = false;
            if (TryComp<ApcPowerReceiverComponent>(uid, out var power))
            {
                if (power.Powered)
                    room.Powered = true;
                else
                    off = true;
            }

            if (GetCategoryMatches(uid) is not { } matches)
                continue;

            foreach (var (c, i) in matches)
            {
                if (off)
                    unpowered[c][i]++;
                else
                    found[c][i]++;
            }
        }

        var achieved = new float[categories.Count];
        var totals = new float[categories.Count];
        var sum = 0f;
        var best = -1;
        for (var c = 0; c < categories.Count; c++)
        {
            var items = categories[c].Items;
            for (var i = 0; i < items.Count; i++)
            {
                var cap = Math.Max(1, items[i].Cap);
                totals[c] += items[i].Weight;
                achieved[c] += items[i].Weight * Math.Min(found[c][i], cap) / cap;
            }

            sum += achieved[c];
            if (achieved[c] > 0 && (best < 0 || achieved[c] > achieved[best]))
                best = c;
        }

        if (best < 0 || sum <= 0 || totals[best] <= 0)
            return;

        var category = categories[best];
        room.Category = category.Name;
        room.CategoryBase = category.Multiplier;
        room.Completeness = achieved[best] / totals[best];
        room.Purity = achieved[best] / sum;

        for (var i = 0; i < category.Items.Count; i++)
        {
            room.CategoryItems.Add(new MRCategoryItemData
            {
                Prototype = category.Items[i].Prototype.Id,
                Found = found[best][i],
                Cap = Math.Max(1, category.Items[i].Cap),
                Unpowered = unpowered[best][i],
                Weight = category.Items[i].Weight,
            });
        }

        for (var c = 0; c < categories.Count; c++)
        {
            if (c != best && achieved[c] > 0)
                room.OtherCategories.Add(new MRCategoryShareData { Category = categories[c].Name, Share = achieved[c] / sum });
        }

        room.OtherCategories.Sort((a, b) => b.Share.CompareTo(a.Share));

        room.CategoryRecognized = region.Tiles.Count >= config.CategoryMinTiles
                                  && room.Completeness >= config.MinCompleteness
                                  && room.Purity >= config.MinPurity;
        if (!room.CategoryRecognized)
            return;

        region.Category = best;
        room.CategoryMultiplier = MathF.Max(1f, category.Multiplier * room.Completeness * room.Purity);
    }

    /// <summary>
    /// MR. Recognized rooms of a listed category pair connected by a door both get the pair bonus,
    /// if both are complete enough and powered. Each pair of rooms counts once, the total per room is capped.
    /// </summary>
    private void ApplyAdjacency(GridData grid,
        Dictionary<Vector2i, Region> tileRegion,
        List<Region> regions,
        List<MRRoomCategoryPrototype> categories,
        MRStationScoreConfigPrototype config)
    {
        if (_pairBonus.Count == 0)
            return;

        var seen = new HashSet<(Region, Region)>();
        var near = new List<Region>(4);
        foreach (var door in grid.Doors)
        {
            near.Clear();
            foreach (var dir in Cardinals)
            {
                if (tileRegion.TryGetValue(door + dir.CardinalToIntVec(), out var region)
                    && region.Category >= 0
                    && !near.Contains(region))
                    near.Add(region);
            }

            for (var i = 0; i < near.Count; i++)
            {
                for (var j = i + 1; j < near.Count; j++)
                {
                    var a = near[i];
                    var b = near[j];
                    if (seen.Contains((b, a)) || !seen.Add((a, b)))
                        continue;

                    if (!_pairBonus.TryGetValue((a.Category, b.Category), out var bonus))
                        continue;

                    var status = MRNeighbourStatus.Bonus;
                    if (a.Data.Completeness < config.AdjacencyMinCompleteness
                        || b.Data.Completeness < config.AdjacencyMinCompleteness)
                        status = MRNeighbourStatus.LowCompleteness;
                    else if (!a.Data.Powered || !b.Data.Powered)
                        status = MRNeighbourStatus.NoPower;

                    AddNeighbour(a, categories[b.Category], bonus, status);
                    AddNeighbour(b, categories[a.Category], bonus, status);
                }
            }
        }

        foreach (var region in regions)
        {
            region.Data.AdjacencyBonus = MathF.Min(region.RawBonus, config.MaxAdjacencyBonus);
        }
    }

    /// <summary>
    /// MR. Finished room types joined by doors directly to each other form groups. A group that has
    /// the required and enough different member types of an offered complex gives every member room its bonus.
    /// </summary>
    private void ApplyComplexes(EntityUid station, GridData grid, Dictionary<Vector2i, Region> tileRegion)
    {
        var offered = _progress.GetComplexes(station);
        if (offered.Count == 0)
            return;

        // MR. Union of rooms with a finished type that share a door.
        var parent = new Dictionary<Region, Region>();
        Region Find(Region r)
        {
            while (parent[r] != r)
                r = parent[r] = parent[parent[r]];
            return r;
        }

        foreach (var region in tileRegion.Values)
        {
            if (region.RoomTypeId != null)
                parent.TryAdd(region, region);
        }

        var near = new List<Region>(4);
        foreach (var door in grid.Doors)
        {
            near.Clear();
            foreach (var dir in Cardinals)
            {
                if (tileRegion.TryGetValue(door + dir.CardinalToIntVec(), out var region)
                    && region.RoomTypeId != null
                    && !near.Contains(region))
                    near.Add(region);
            }

            for (var i = 1; i < near.Count; i++)
            {
                parent[Find(near[i])] = Find(near[0]);
            }
        }

        var groups = parent.Keys.GroupBy(Find).Select(g => g.ToList()).ToList();
        foreach (var complexId in offered)
        {
            var complex = _proto.Index(complexId);
            foreach (var group in groups)
            {
                var members = group.Where(r => complex.Members.Contains(r.RoomTypeId!.Value)).ToList();
                var types = members.Select(r => r.RoomTypeId!.Value).ToHashSet();
                if (types.Count < complex.MinRooms || !complex.Required.All(types.Contains))
                    continue;

                foreach (var room in members)
                {
                    if (complex.Bonus <= room.Data.ComplexBonus)
                        continue;

                    room.Data.ComplexBonus = complex.Bonus;
                    room.Data.Complex = complex.Name;
                }
            }
        }
    }

    private static void AddNeighbour(Region region, MRRoomCategoryPrototype other, float bonus, MRNeighbourStatus status)
    {
        region.Data.Neighbours.Add(new MRNeighbourData
        {
            Category = other.Name,
            Bonus = bonus,
            Status = status,
        });

        if (status == MRNeighbourStatus.Bonus)
            region.RawBonus += bonus;
    }

    #endregion

    /// <summary>
    /// MR. How much of this equipment stands among the entities (hint tasks): powered if it needs power,
    /// fixed if it must be; a stack counts as its amount.
    /// </summary>
    public int CountEquipment(IEnumerable<EntityUid> entities, MRRoomEquipmentEntry entry)
    {
        var count = 0;
        foreach (var uid in entities)
        {
            if (TerminatingOrDeleted(uid))
                continue;

            if (entry.RequireAnchored && !Transform(uid).Anchored)
                continue;

            if (!Matches(uid, entry))
                continue;

            if (entry.RequirePower
                && TryComp<ApcPowerReceiverComponent>(uid, out var power)
                && !power.Powered)
                continue;

            count += TryComp<StackComponent>(uid, out var stack) ? stack.Count : 1;
        }

        return count;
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
        public readonly Dictionary<Vector2i, List<EntityUid>> Lights = new();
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
    }

    #endregion
}
