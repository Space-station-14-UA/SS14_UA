#nullable enable
using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Mriya.StationScore;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Atmos;
using Content.Shared.Cargo.Components;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Checks the station score: enclosed room multiplier and room type bonus.
public sealed class MRStationScoreTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Dirty = true,
    };

    [TestPrototypes]
    private const string Prototypes = @"
- type: mrStationScoreConfig
  id: MRTestScore
  defaultTilePrice: 1
  enclosedMultiplier: 2
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  roomTypes: [ MRTestRoom ]

- type: mrRoomType
  id: MRTestRoom
  name: mr-room-type-bar
  multiplier: 3
  minTiles: 4
  equipment:
  - name: mr-room-equipment-table
    prototypes: [ TableBase ]
    count: 2
    requirePower: false

- type: mrStationScoreConfig
  id: MRTestStartScore
  defaultTilePrice: 1
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  subtractStartScore: true
  startScoreDelay: 0

- type: mrStationScoreConfig
  id: MRTestIgnoreScore
  defaultTilePrice: 1
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  ignoreGrids:
    components: [ TradeStation ]

- type: entity
  id: MRTestIgnoreStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestIgnoreScore

- type: mrStationScoreConfig
  id: MRTestNegativeScore
  defaultTilePrice: 1
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  subtractStartScore: true
  startScoreDelay: 0
  startScore: 5
  allowNegative: true

- type: entity
  id: MRTestNegativeStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestNegativeScore

- type: entity
  id: MRTestStartStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestStartScore

# MR. A real wall lamp with a tube that works without a power net.
- type: entity
  id: MRTestLitLamp
  parent: Poweredlight
  components:
  - type: ApcPowerReceiver
    needsPower: false

- type: entity
  id: MRTestScoreStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestScore

- type: mrStationScoreConfig
  id: MRTestUpkeepScore
  defaultTilePrice: 1
  enclosedMultiplier: 2
  openFactor: 0.01
  decorWhitelist:
    components: [ Item ]
  decorPerPrototype: 2
  decorFullDensity: 1
  maxDecorBonus: 0.9
  trashWhitelist:
    tags: [ Trash ]
  trashPenalty: 0.1
  tilesPerLight: 20
  maxDarkPenalty: 0.5
  maxTotalPenalty: 0.6

- type: entity
  id: MRTestUpkeepStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestUpkeepScore

- type: mrStationScoreConfig
  id: MRTestComplexScore
  defaultTilePrice: 1
  enclosedMultiplier: 2
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  roomTypes: [ MRTestRoom, MRTestRoomB ]

- type: mrRoomType
  id: MRTestRoomB
  name: mr-room-type-kitchen
  multiplier: 2
  minTiles: 4
  equipment:
  - name: mr-room-equipment-seat
    prototypes: [ ChairBase ]
    count: 2
    requirePower: false

- type: mrRoomComplex
  id: MRTestComplex
  name: mr-room-complex-agro
  members: [ MRTestRoom, MRTestRoomB ]
  required: [ MRTestRoom ]
  minRooms: 2
  bonus: 0.5

- type: mrConstructionProgression
  id: MRTestComplexProgression
  milestones:
  - threshold: 0
    complexes: [ MRTestComplex ]

- type: entity
  id: MRTestComplexStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestComplexScore
  - type: MRConstructionProgress
    progression: MRTestComplexProgression

- type: mrStationScoreConfig
  id: MRTestBeaconScore
  defaultTilePrice: 1
  enclosedMultiplier: 2
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  roomMultiplierScale: 1.5
  roomTypes: [ MRTestBeaconStore, MRTestBeaconPowered, MRTestBeaconCargo, MRTestBeaconBar ]

# MR. A beacon type with its own equipment: the beacon alone gives no bonus.
- type: mrRoomType
  id: MRTestBeaconBar
  name: mr-room-type-bar
  multiplier: 2
  minTiles: 4
  requirePower: false
  beaconAliases: [ ""тестбар"" ]
  equipment:
  - name: mr-hint-item-table
    prototypes: [ TableBase ]
    count: 2
    requirePower: false

- type: entity
  id: MRTestBeaconBarText
  parent: DefaultStationBeacon
  components:
  - type: NavMapBeacon
    text: ""Тестбар""

- type: mrRoomType
  id: MRTestBeaconStore
  name: mr-room-type-warehouse
  multiplier: 2
  minTiles: 4
  requirePower: false
  beaconAliases: [ ""склад"", ""storage"" ]

- type: mrRoomType
  id: MRTestBeaconCargo
  name: mr-room-type-cargo
  multiplier: 3
  minTiles: 4
  requirePower: false
  beaconAliases: [ ""склад карго"" ]

- type: mrRoomType
  id: MRTestBeaconPowered
  name: mr-room-type-kitchen
  multiplier: 2
  minTiles: 4
  beaconAliases: [ ""кухня"" ]

- type: entity
  id: MRTestBeaconStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestBeaconScore

- type: entity
  id: MRTestBeaconStoreText
  parent: DefaultStationBeacon
  components:
  - type: NavMapBeacon
    text: ""  СКЛАД ""

- type: entity
  id: MRTestBeaconCargoText
  parent: DefaultStationBeacon
  components:
  - type: NavMapBeacon
    text: ""Великий склад карго №2""

- type: entity
  id: MRTestBeaconKitchenText
  parent: DefaultStationBeacon
  components:
  - type: NavMapBeacon
    text: ""Кухня""

- type: entity
  id: MRTestBeaconUnknownText
  parent: DefaultStationBeacon
  components:
  - type: NavMapBeacon
    text: ""Кімната Петра""

- type: mrStationScoreConfig
  id: MRTestCorridorScore
  defaultTilePrice: 1
  enclosedMultiplier: 2
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  corridorRatio: 2.5
  corridorMaxWidth: 5
  hallMinDoors: 6
  corridorItemBonus: 0.1
  maxCorridorBonus: 0.15
  corridorItems: [ PottedPlantBase ]
  roomTypes: [ MRTestRoom, MRTestRoomB ]

- type: entity
  id: MRTestCorridorStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestCorridorScore
";

    [SidedDependency(Side.Server)] private ITileDefinitionManager _sTileDef = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _sMap = default!;
    [SidedDependency(Side.Server)] private ServerStationSystem _sStation = default!;
    [SidedDependency(Side.Server)] private MRStationScoreSystem _sScore = default!;
    [SidedDependency(Side.Server)] private IEntityManager _sEntMan = default!;
    [SidedDependency(Side.Server)] private IPrototypeManager _sProto = default!;

    [Test]
    [Description("Enclosed rooms get the enclosed multiplier, rooms with the right equipment get the room type multiplier.")]
    public async Task ScoreCountsRooms()
    {
        EntityUid station = default;
        Entity<MapGridComponent> grid = default;

        // Layout: walls on the border of 0..4 x 0..4 (16 wall tiles, 3x3 room inside),
        // plus 2 columns of open floor at x = 5..6 (10 tiles).
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 6; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(grid, new Vector2i(x, y), steel);
            }

            for (var x = 0; x <= 4; x++)
            for (var y = 0; y <= 4; y++)
            {
                if (x == 0 || y == 0 || x == 4 || y == 4)
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(grid, x + 0.5f, y + 0.5f));
            }

            station = _sEntMan.SpawnEntity("MRTestScoreStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            // 16 walls * 1 + 9 enclosed * 1 * 2 + 10 open * 1.
            Assert.That(_sScore.GetScore(station), Is.EqualTo(44f).Within(0.01f));

            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 1.5f, 1.5f));
            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 2.5f, 1.5f));
        });

        await RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            // 16 walls + 9 enclosed * 2 * 3 (room type) + 10 open.
            Assert.That(_sScore.GetScore(station), Is.EqualTo(80f).Within(0.01f));
        });
    }

    [Test]
    [Description("Finished rooms joined by a door form an offered complex: both get its bonus.")]
    public async Task ComplexJoinsRoomsByDoor()
    {
        EntityUid station = default;

        // Layout: two 3x3 rooms (x 1..3 and 5..7) with a shared wall at x = 4 and an airlock at (4, 2).
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 8; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(grid, new Vector2i(x, y), steel);
                var border = x == 0 || y == 0 || x == 4 || x == 8 || y == 4;
                if (!border)
                    continue;

                var proto = x == 4 && y == 2 ? "Airlock" : "WallSolid";
                _sEntMan.SpawnEntity(proto, new EntityCoordinates(grid, x + 0.5f, y + 0.5f));
            }

            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 1.5f, 1.5f));
            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 2.5f, 1.5f));
            _sEntMan.SpawnEntity("Chair", new EntityCoordinates(grid, 5.5f, 1.5f));
            _sEntMan.SpawnEntity("Chair", new EntityCoordinates(grid, 6.5f, 1.5f));

            station = _sEntMan.SpawnEntity("MRTestComplexStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);

            // MR. The first calculation reaches the milestone at 0, which offers the complex.
            _sScore.Recalculate((station, comp));
            _sScore.Recalculate((station, comp));

            // 27 walls and the door + 9 * 2 * 3 * 1.5 + 9 * 2 * 2 * 1.5.
            Assert.That(_sScore.GetScore(station), Is.EqualTo(162f).Within(0.01f));
        });
    }

    [Test]
    [Description("Open areas are worth almost nothing; varied things fill a room; trash and darkness take points away.")]
    public async Task UpkeepChangesRoomScore()
    {
        EntityUid station = default;

        // Same layout as ScoreCountsRooms: a 3x3 room and 10 tiles open to space.
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 6; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(grid, new Vector2i(x, y), steel);
                if (x <= 4 && (x == 0 || y == 0 || x == 4 || y == 4))
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(grid, x + 0.5f, y + 0.5f));
            }

            // MR. 3 pens count as 2 (decorPerPrototype), 1 paper: 3 things on 9 tiles.
            for (var i = 0; i < 3; i++)
                _sEntMan.SpawnEntity("Pen", new EntityCoordinates(grid, 1.5f, 1.5f));
            _sEntMan.SpawnEntity("Paper", new EntityCoordinates(grid, 2.5f, 2.5f));
            _sEntMan.SpawnEntity("FoodPacketBoritosTrash", new EntityCoordinates(grid, 3.5f, 3.5f));

            station = _sEntMan.SpawnEntity("MRTestUpkeepStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            // MR. Fill +0.3; trash -0.1 and no light -0.5, capped at -0.6.
            // 16 walls + 9 * 2 * 1.3 * 0.4 + 10 open * 0.01.
            Assert.That(_sScore.GetScore(station), Is.EqualTo(25.46f).Within(0.01f));
        });
    }

    [Test]
    public async Task StartScoreIsSubtracted()
    {
        EntityUid station = default;
        EntityUid grid = default;
        Tile steel = default;

        // MR. 5 open tiles at round start.
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var gridEnt = _sMap.CreateGridEntity(mapId);
            grid = gridEnt;
            steel = new Tile(_sTileDef["FloorSteel"].TileId);
            for (var x = 0; x < 5; x++)
                _sMap.SetTile(gridEnt, new Vector2i(x, 0), steel);

            station = _sEntMan.SpawnEntity("MRTestStartStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, gridEnt);
        });

        await RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));
            Assert.That(comp.StartScore, Is.EqualTo(5f).Within(0.01f));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(0f).Within(0.01f));

            // MR. 3 more tiles: only they count.
            var gridComp = _sEntMan.GetComponent<MapGridComponent>(grid);
            for (var x = 5; x < 8; x++)
                _sMap.SetTile(grid, gridComp, new Vector2i(x, 0), steel);
            _sScore.Recalculate((station, comp));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(3f).Within(0.01f));

            // MR. Below the start value the score stays 0.
            for (var x = 1; x < 8; x++)
                _sMap.SetTile(grid, gridComp, new Vector2i(x, 0), Tile.Empty);
            _sScore.Recalculate((station, comp));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(0f).Within(0.01f));
        });
    }

    [Test]
    [Description("A station beacon names the room type without equipment; unknown text, two types, a small or unpowered room count nothing.")]
    public async Task BeaconNamesRoom()
    {
        EntityUid station = default;
        EntityUid grid = default;

        // MR. Same layout as ScoreCountsRooms: a 3x3 room and 10 tiles open to space.
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var gridEnt = _sMap.CreateGridEntity(mapId);
            grid = gridEnt;
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 6; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(gridEnt, new Vector2i(x, y), steel);
                if (x <= 4 && (x == 0 || y == 0 || x == 4 || y == 4))
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(gridEnt, x + 0.5f, y + 0.5f));
            }

            station = _sEntMan.SpawnEntity("MRTestBeaconStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, gridEnt);
        });

        await RunTicksSync(30);

        var spawned = new List<EntityUid>();

        void Place(params string[] beacons)
        {
            foreach (var uid in spawned)
                _sEntMan.DeleteEntity(uid);
            spawned.Clear();
            for (var i = 0; i < beacons.Length; i++)
                spawned.Add(_sEntMan.SpawnEntity(beacons[i], new EntityCoordinates(grid, 1.5f + i, 2.5f)));
        }

        Content.Shared._Mriya.StationScore.MRRoomScoreData Room()
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));
            return comp.LastResult!.Rooms[0];
        }

        await Server.WaitAssertion(() =>
        {
            // MR. No beacon: 16 walls + 9 enclosed * 2 * 1.5 (scale) + 10 open.
            Room();
            Assert.That(_sScore.GetScore(station), Is.EqualTo(53f).Within(0.01f));

            // MR. "  СКЛАД ": exact alias, case and spaces ignored. 9 * 2 * 2 (type) * 1.5.
            Place("MRTestBeaconStoreText");
            var room = Room();
            Assert.That(room.RoomTypeId, Is.EqualTo("MRTestBeaconStore"));
            Assert.That(room.TypeSource, Is.EqualTo(Content.Shared._Mriya.StationScore.MRRoomTypeSource.Beacon));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(80f).Within(0.01f));

            // MR. Two identical beacons count once.
            Place("MRTestBeaconStoreText", "MRTestBeaconStoreText");
            Assert.That(Room().RoomTypeId, Is.EqualTo("MRTestBeaconStore"));

            // MR. Longest alias inside the text wins: "склад карго" over "склад".
            Place("MRTestBeaconCargoText");
            Assert.That(Room().RoomTypeId, Is.EqualTo("MRTestBeaconCargo"));

            // MR. Unknown text is ignored, with a hint.
            Place("MRTestBeaconUnknownText");
            room = Room();
            Assert.That(room.RoomTypeId, Is.Null);
            Assert.That(room.BeaconProblem, Is.EqualTo("mr-station-score-beacon-unknown"));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(53f).Within(0.01f));

            // MR. Two different types: none counts.
            Place("MRTestBeaconStoreText", "MRTestBeaconCargoText");
            room = Room();
            Assert.That(room.RoomTypeId, Is.Null);
            Assert.That(room.BeaconProblem, Is.EqualTo("mr-station-score-beacon-conflict"));

            // MR. A type that needs power does not count in a room without power.
            Place("MRTestBeaconKitchenText");
            room = Room();
            Assert.That(room.RoomTypeId, Is.Null);
            Assert.That(room.BeaconProblem, Is.EqualTo("mr-station-score-beacon-power"));
        });
    }

    [Test]
    [Description("Beacon text matching: exact alias first, then the longest alias found as whole words; ties are ignored.")]
    public async Task BeaconTextMatching()
    {
        await Server.WaitAssertion(() =>
        {
            var proto = Server.ResolveDependency<Robust.Shared.Prototypes.IPrototypeManager>();
            var config = proto.Index<Content.Shared._Mriya.StationScore.MRStationScoreConfigPrototype>("MRGreatConstructionScore");
            var aliases = new List<(string, Content.Shared._Mriya.StationScore.MRRoomTypePrototype)>();
            var seen = new Dictionary<string, string>();
            foreach (var id in config.RoomTypes)
            {
                var type = proto.Index(id);
                foreach (var alias in type.BeaconAliases)
                {
                    var key = MRStationScoreSystem.NormalizeBeacon(alias);
                    // MR. One alias names one room type only.
                    Assert.That(!seen.TryGetValue(key, out var other) || other == type.ID,
                        $"Alias '{alias}' is used by {other} and {type.ID}.");
                    seen[key] = type.ID;
                    aliases.Add((key, type));
                }
            }

            string? Match(string text) => MRStationScoreSystem.MatchBeacon(text, aliases)?.ID;
            Assert.That(Match("Склад"), Is.EqualTo("MRRoomWarehouse"));
            Assert.That(Match("склад насіння"), Is.EqualTo("MRRoomSeedStore"));
            Assert.That(Match("Холодний  склад!"), Is.EqualTo("MRRoomColdStorage"));
            Assert.That(Match("Cargo Bay"), Is.EqualTo("MRRoomCargo"));
            Assert.That(Match("Бар і док"), Is.Null, "Two aliases of the same length: ambiguous.");
            Assert.That(Match("Новий бар біля прибуття"), Is.EqualTo("MRRoomArrivals"), "The longest alias wins.");
            Assert.That(Match("Барбершоп"), Is.Null, "Whole words only.");
            Assert.That(Match("Кімната Петра"), Is.Null);
        });
    }

    [Test]
    [Description("The starting value is a constant from the config; breaking the start station takes the score below zero.")]
    public async Task ScoreGoesNegative()
    {
        EntityUid station = default;
        EntityUid grid = default;

        // MR. 8 open tiles at round start, the config says the start is worth 5.
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var gridEnt = _sMap.CreateGridEntity(mapId);
            grid = gridEnt;
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);
            for (var x = 0; x < 8; x++)
                _sMap.SetTile(gridEnt, new Vector2i(x, 0), steel);

            station = _sEntMan.SpawnEntity("MRTestNegativeStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, gridEnt);
        });

        await RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));
            Assert.That(comp.StartScore, Is.EqualTo(5f).Within(0.01f), "The constant, not the measured 8.");
            Assert.That(comp.RawScore, Is.EqualTo(8f).Within(0.01f));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(3f).Within(0.01f));

            // MR. 6 tiles broken: 2 left, 3 below the start.
            var gridComp = _sEntMan.GetComponent<MapGridComponent>(grid);
            for (var x = 2; x < 8; x++)
                _sMap.SetTile(grid, gridComp, new Vector2i(x, 0), Tile.Empty);
            _sScore.Recalculate((station, comp));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(-3f).Within(0.01f));
        });
    }

    [Test]
    [Description("Breathable air (DESIGN.md 4, stage 2): normal station air counts, space, thin, hot, low-oxygen or plasma air does not.")]
    public async Task BreathableAir()
    {
        await Server.WaitAssertion(() =>
        {
            var config = _sProto.Index<MRStationScoreConfigPrototype>("MRGreatConstructionScore");
            Assert.That(config.AirBonus, Is.GreaterThan(0f), "The mode gives a bonus for good air.");

            GasMixture Air(float oxygen, float nitrogen, float temperature = Atmospherics.T20C)
            {
                var air = new GasMixture(Atmospherics.CellVolume) { Temperature = temperature };
                air.AdjustMoles(Gas.Oxygen, oxygen);
                air.AdjustMoles(Gas.Nitrogen, nitrogen);
                return air;
            }

            const float o2 = Atmospherics.OxygenMolesStandard;
            const float n2 = Atmospherics.NitrogenMolesStandard;

            Assert.That(MRStationScoreSystem.IsBreathable(Air(o2, n2), config), Is.True, "Normal station air.");
            Assert.That(MRStationScoreSystem.IsBreathable(GasMixture.SpaceGas, config), Is.False, "Space.");
            Assert.That(MRStationScoreSystem.IsBreathable(null, config), Is.False, "No air data.");
            Assert.That(MRStationScoreSystem.IsBreathable(Air(o2 / 2, n2 / 2), config), Is.False, "Half pressure.");
            Assert.That(MRStationScoreSystem.IsBreathable(Air(0f, o2 + n2), config), Is.False, "Nitrogen only.");
            Assert.That(MRStationScoreSystem.IsBreathable(Air(o2, n2, Atmospherics.T20C + 100f), config), Is.False, "Too hot.");

            var plasma = Air(o2, n2);
            plasma.AdjustMoles(Gas.Plasma, 1f);
            Assert.That(MRStationScoreSystem.IsBreathable(plasma, config), Is.False, "Plasma in the air.");
        });
    }

    [Test]
    [Description("Grids the game adds to the station (trading outpost) do not count for the score.")]
    public async Task IgnoredGridsDoNotCount()
    {
        await Server.WaitAssertion(() =>
        {
            _sMap.CreateMap(out var mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);
            var station = _sEntMan.SpawnEntity("MRTestIgnoreStation", MapCoordinates.Nullspace);

            // MR. Our grid: 4 open tiles. The trading outpost: 10 tiles far away.
            var ours = _sMap.CreateGridEntity(mapId);
            for (var x = 0; x < 4; x++)
                _sMap.SetTile(ours, new Vector2i(x, 0), steel);
            _sStation.AddGridToStation(station, ours);

            var trade = _sMap.CreateGridEntity(mapId);
            _sEntMan.GetComponent<TransformComponent>(trade).LocalPosition = new System.Numerics.Vector2(100, 100);
            for (var x = 0; x < 10; x++)
                _sMap.SetTile(trade, new Vector2i(x, 0), steel);
            _sEntMan.AddComponent<TradeStationComponent>(trade);
            _sStation.AddGridToStation(station, trade);

            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));
            Assert.That(_sScore.GetScore(station), Is.EqualTo(4f).Within(0.01f));
            Assert.That(_sScore.IsScoredGrid(station, trade), Is.False);
        });
    }

    [Test]
    [Description("Hint tasks 'room + equipment': a beacon room remembers what stands in it; a stack counts as its amount.")]
    public async Task BeaconRoomEquipment()
    {
        EntityUid station = default;
        EntityUid grid = default;

        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var gridEnt = _sMap.CreateGridEntity(mapId);
            grid = gridEnt;
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 4; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(gridEnt, new Vector2i(x, y), steel);
                if (x == 0 || y == 0 || x == 4 || y == 4)
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(gridEnt, x + 0.5f, y + 0.5f));
            }

            station = _sEntMan.SpawnEntity("MRTestBeaconStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, gridEnt);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var tables = new Content.Shared._Mriya.StationScore.MRRoomEquipmentEntry
            {
                Name = "mr-hint-item-table",
                Prototypes = [ "TableBase" ],
            };
            var gold = new Content.Shared._Mriya.StationScore.MRRoomEquipmentEntry
            {
                Name = "mr-hint-item-gold",
                Prototypes = [ "IngotGold" ],
            };

            // MR. Tables without a beacon: no beacon room.
            _sEntMan.SpawnEntity("TableWood", new EntityCoordinates(grid, 1.5f, 1.5f));
            _sEntMan.SpawnEntity("TableWood", new EntityCoordinates(grid, 2.5f, 1.5f));
            var ingot = _sEntMan.SpawnEntity("IngotGold1", new EntityCoordinates(grid, 3.5f, 1.5f));
            _sEntMan.System<Content.Shared.Stacks.SharedStackSystem>().SetCount(ingot, 5);
            _sScore.Recalculate((station, comp));
            Assert.That(comp.RoomSnapshots, Is.Empty);

            // MR. The beacon names the room: its equipment is counted.
            _sEntMan.SpawnEntity("MRTestBeaconStoreText", new EntityCoordinates(grid, 2.5f, 2.5f));
            _sScore.Recalculate((station, comp));
            Assert.That(comp.RoomSnapshots, Has.Count.EqualTo(1));
            var room = comp.RoomSnapshots[0];
            Assert.That(room.RoomType.Id, Is.EqualTo("MRTestBeaconStore"));
            Assert.That(_sScore.CountEquipment(room.Entities, tables), Is.EqualTo(2));
            Assert.That(_sScore.CountEquipment(room.Entities, gold), Is.EqualTo(5));
        });
    }

    [Test]
    [Description("A beacon of a room type with equipment gives the bonus only when the equipment is there; the beacon still names the room for tasks.")]
    public async Task BeaconNeedsEquipment()
    {
        EntityUid station = default;
        EntityUid grid = default;

        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var gridEnt = _sMap.CreateGridEntity(mapId);
            grid = gridEnt;
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 4; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(gridEnt, new Vector2i(x, y), steel);
                if (x == 0 || y == 0 || x == 4 || y == 4)
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(gridEnt, x + 0.5f, y + 0.5f));
            }

            station = _sEntMan.SpawnEntity("MRTestBeaconStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, gridEnt);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);

            // MR. Beacon alone: no room type, a hint what is missing, but the task still sees the beacon room.
            _sEntMan.SpawnEntity("MRTestBeaconBarText", new EntityCoordinates(grid, 2.5f, 2.5f));
            _sEntMan.SpawnEntity("TableWood", new EntityCoordinates(grid, 1.5f, 1.5f));
            _sScore.Recalculate((station, comp));
            var room = comp.LastResult!.Rooms[0];
            Assert.That(room.RoomTypeId, Is.Null);
            Assert.That(room.BeaconProblem, Is.EqualTo("mr-station-score-beacon-equipment"));
            Assert.That(room.BeaconMissing, Does.Contain("1"));
            Assert.That(comp.RoomSnapshots, Has.Count.EqualTo(1));

            // MR. With both tables the beacon gives the type.
            _sEntMan.SpawnEntity("TableWood", new EntityCoordinates(grid, 3.5f, 1.5f));
            _sScore.Recalculate((station, comp));
            room = comp.LastResult!.Rooms[0];
            Assert.That(room.RoomTypeId, Is.EqualTo("MRTestBeaconBar"));
            Assert.That(room.TypeSource, Is.EqualTo(Content.Shared._Mriya.StationScore.MRRoomTypeSource.Beacon));
            Assert.That(room.BeaconProblem, Is.Null);
        });
    }

    [Test]
    [Description("A room with no machines is powered when a working lamp on its wall shines into it; a lamp on its wall shining out does not count.")]
    public async Task WallLampPowersRoom()
    {
        EntityUid station = default;
        EntityUid lamp = default;

        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 4; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(grid, new Vector2i(x, y), steel);
                if (x == 0 || y == 0 || x == 4 || y == 4)
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(grid, x + 0.5f, y + 0.5f));
            }

            // MR. On the west wall, turned west: it shines out of the room.
            lamp = _sEntMan.SpawnEntity("MRTestLitLamp", new EntityCoordinates(grid, 0.5f, 2.5f));
            _sEntMan.System<SharedTransformSystem>().SetLocalRotation(lamp, -MathF.PI / 2f);
            station = _sEntMan.SpawnEntity("MRTestScoreStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));
            var powered = false;
            foreach (var room in comp.LastResult!.Rooms)
            {
                powered |= room.Powered;
            }

            Assert.That(powered, Is.False);

            // MR. Turned east, into the room.
            _sEntMan.System<SharedTransformSystem>().SetLocalRotation(lamp, MathF.PI / 2f);
        });

        await RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));
            var powered = false;
            var lights = 0;
            foreach (var room in comp.LastResult!.Rooms)
            {
                powered |= room.Powered;
                lights += room.Lights;
            }

            Assert.That(powered, Is.True);
            Assert.That(lights, Is.EqualTo(1));
        });
    }

    [Test]
    [Description("A long room 2 tiles wide is a corridor: its plants give a bonus up to the cap; a square room and a passage 1 tile wide are not.")]
    public async Task CorridorGetsBonus()
    {
        EntityUid station = default;

        // Layout: a corridor 8x2 inside walls (x 0..9, y 0..3), a 3x3 room above it (x 0..4, y 3..7)
        // and a passage 1x4 next to the room (x 4..6, y 3..8).
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 9; x++)
            for (var y = 0; y <= 8; y++)
            {
                var corridorWall = y <= 3 && (x == 0 || x == 9 || y == 0 || y == 3);
                var roomWall = x <= 4 && y is >= 3 and <= 7 && (x == 0 || x == 4 || y == 3 || y == 7);
                var passageWall = x is >= 4 and <= 6 && y >= 3 && (x == 4 || x == 6 || y == 3 || y == 8);
                var inside = y is 1 or 2 && x is > 0 and < 9
                             || x is > 0 and < 4 && y is > 3 and < 7
                             || x == 5 && y is > 3 and < 8;
                if (!corridorWall && !roomWall && !passageWall && !inside)
                    continue;

                _sMap.SetTile(grid, new Vector2i(x, y), steel);
                if (corridorWall || roomWall || passageWall)
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(grid, x + 0.5f, y + 0.5f));
            }

            _sEntMan.SpawnEntity("PottedPlant1", new EntityCoordinates(grid, 2.5f, 1.5f));
            _sEntMan.SpawnEntity("PottedPlant1", new EntityCoordinates(grid, 5.5f, 1.5f));

            station = _sEntMan.SpawnEntity("MRTestCorridorStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            var result = comp.LastResult!;
            MRRoomScoreData? corridor = null;
            MRRoomScoreData? square = null;
            MRRoomScoreData? passage = null;
            foreach (var room in result.Rooms)
            {
                if (room.Tiles == 16)
                    corridor = room;
                else if (room.Tiles == 9)
                    square = room;
                else if (room.Tiles == 4)
                    passage = room;
            }

            Assert.That(corridor, Is.Not.Null);
            Assert.That(square, Is.Not.Null);
            Assert.That(corridor!.Corridor, Is.True);
            Assert.That(corridor.CorridorItems, Is.EqualTo(2));

            // MR. Two plants give 2 x 10%, capped at 15%.
            Assert.That(corridor.CorridorBonus, Is.EqualTo(0.15f).Within(0.001f));
            Assert.That(corridor.Score, Is.EqualTo(16f * 2f * 1.15f).Within(0.01f));
            Assert.That(square!.Corridor, Is.False);
            Assert.That(passage, Is.Not.Null);
            Assert.That(passage!.Corridor, Is.False);
        });
    }

    [Test]
    [Description("A room with the equipment of two room types takes the type the station does not have yet.")]
    public async Task RoomTakesMissingType()
    {
        EntityUid station = default;

        // Layout: two 3x3 rooms (x 1..3 and 5..7) with a shared wall at x = 4, no door.
        // The left one has tables and chairs (both types), the right one only tables.
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 8; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(grid, new Vector2i(x, y), steel);
                if (x == 0 || y == 0 || x == 4 || x == 8 || y == 4)
                    _sEntMan.SpawnEntity("WallSolid", new EntityCoordinates(grid, x + 0.5f, y + 0.5f));
            }

            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 1.5f, 1.5f));
            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 2.5f, 1.5f));
            _sEntMan.SpawnEntity("Chair", new EntityCoordinates(grid, 1.5f, 3.5f));
            _sEntMan.SpawnEntity("Chair", new EntityCoordinates(grid, 2.5f, 3.5f));
            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 5.5f, 1.5f));
            _sEntMan.SpawnEntity("Table", new EntityCoordinates(grid, 6.5f, 1.5f));

            station = _sEntMan.SpawnEntity("MRTestCorridorStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            var types = new List<string?>();
            foreach (var room in comp.LastResult!.Rooms)
            {
                types.Add(room.RoomTypeId);
            }

            // MR. The right room is MRTestRoom (tables), so the left one, which fits both, is MRTestRoomB.
            Assert.That(types, Is.EquivalentTo(new[] { "MRTestRoom", "MRTestRoomB" }));
        });
    }
}
