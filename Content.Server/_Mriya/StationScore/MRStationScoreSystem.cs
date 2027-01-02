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
        SubscribeLocalEvent<MRConstructionMapComponent, BoundUIOpenedEvent>(OnMapOpened);
        SubscribeLocalEvent<MRConstructionMapComponent, MRConstructionMapRefreshMessage>(OnMapRefresh);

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
            MaxCorridorBonus = config.MaxCorridorBonus,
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
        var exclusive = ExclusiveEntries(roomTypes);
        var aliases = BuildBeaconAliases(roomTypes);
        var categories = config.Categories.Select(id => _proto.Index(id)).ToList();
        BuildCategoryIndex(config, categories);
        var total = 0f;
        var enclosedTiles = new Dictionary<string, int>();
        var enclosedNow = new Dictionary<EntityUid, HashSet<Vector2i>>();
        var snapshots = new List<MRRoomSnapshot>();
        var presentTypes = new HashSet<string>();
        var shapes = new List<MRRoomShape>();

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
                    EvaluateRoomTypes(ent, region, roomTypes, exclusive, region.Data);
                // MR. Same power check as the room types: a powered machine or a working lamp in the room
                // or on its walls (power storage rooms have no machines that take power).
                // ClassifyRoom below may also mark it powered by any powered thing inside.
                region.Data.Powered = HasPower(grid, region);
                ClassifyRoom(region, categories, config);
                EvaluateUpkeep(grid, region, config);
            }

            // MR. Room types without a beacon are chosen when all rooms of the grid are seen; then corridors.
            ResolveRoomTypes(ent, regions, presentTypes);
            foreach (var region in regions)
            {
                if (!region.Enclosed)
                    continue;

                EvaluateCorridor(grid, region, config);
                FillEquipment(grid, region);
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
                                      * (1f + room.CorridorBonus)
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
                shapes.Add(new MRRoomShape(grid.Grid.Owner, region.Tiles, Outline(region), room));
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
        ent.Comp.RoomShapes = shapes;

        var ev = new MRStationScoreCalculatedEvent(total);
        RaiseLocalEvent(ent, ref ev);
        UpdateMaps(ent);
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
}
