#nullable enable
using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Mriya.StationScore;
using Content.Server.Station.Systems;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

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

- type: entity
  id: MRTestStartStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestStartScore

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
";

    [SidedDependency(Side.Server)] private ITileDefinitionManager _sTileDef = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _sMap = default!;
    [SidedDependency(Side.Server)] private ServerStationSystem _sStation = default!;
    [SidedDependency(Side.Server)] private MRStationScoreSystem _sScore = default!;
    [SidedDependency(Side.Server)] private IEntityManager _sEntMan = default!;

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
}
