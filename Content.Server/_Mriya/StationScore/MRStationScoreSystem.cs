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
