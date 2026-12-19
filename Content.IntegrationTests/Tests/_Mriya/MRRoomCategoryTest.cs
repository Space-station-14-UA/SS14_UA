#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Mriya.StationScore;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Checks room recognition by content: completeness, purity and the neighbour bonus.
public sealed class MRRoomCategoryTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Dirty = true,
    };

    [TestPrototypes]
    private const string Prototypes = @"
- type: mrStationScoreConfig
  id: MRTestCategoryScore
  defaultTilePrice: 1
  enclosedMultiplier: 2
  openFactor: 1
  maxDecorBonus: 0
  maxDarkPenalty: 0
  categories: [ MRTestCategoryA, MRTestCategoryB ]
  minCompleteness: 0.4
  minPurity: 0.6
  adjacencyBonus:
    high: 0.15
  maxAdjacencyBonus: 0.3
  adjacencyMinCompleteness: 0.5
  adjacencyPairs:
  - { a: MRTestCategoryA, b: MRTestCategoryB, evidence: high }

- type: mrRoomCategory
  id: MRTestCategoryA
  name: mr-room-category-bar
  multiplier: 3
  items:
  - { prototype: Table, weight: 3, cap: 2 }
  - { prototype: Chair, weight: 1, cap: 1 }

- type: mrRoomCategory
  id: MRTestCategoryB
  name: mr-room-category-library
  multiplier: 3
  items:
  - { prototype: Rack, weight: 2, cap: 1 }
  - { prototype: Bookshelf, weight: 2, cap: 1 }

- type: entity
  id: MRTestCategoryStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestCategoryScore

- type: entity
  id: MRTestPoweredThing
  components:
  - type: Transform
    anchored: true
  - type: ApcPowerReceiver
    needsPower: false
";

    [SidedDependency(Side.Server)] private ITileDefinitionManager _sTileDef = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _sMap = default!;
    [SidedDependency(Side.Server)] private ServerStationSystem _sStation = default!;
    [SidedDependency(Side.Server)] private MRStationScoreSystem _sScore = default!;
    [SidedDependency(Side.Server)] private IEntityManager _sEntMan = default!;

    [Test]
    [Description("Rooms are recognized by content; neighbours behind a door get the pair bonus only when both are powered; mixed rooms are not recognized.")]
    public async Task CategoriesAndNeighbours()
    {
        EntityUid station = default;
        Entity<MapGridComponent> grid = default;

        // Layout: walls on the border of 0..8 x 0..4 and a wall at x = 4 with an airlock at (4, 2).
        // Room A: x 1..3, room B: x 5..7 (9 tiles each). 27 wall and door tiles.
        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);

            for (var x = 0; x <= 8; x++)
            for (var y = 0; y <= 4; y++)
            {
                _sMap.SetTile(grid, new Vector2i(x, y), steel);
                if (x == 4 && y == 2)
                    _sEntMan.SpawnEntity("Airlock", Coords(grid, x, y));
                else if (x == 0 || y == 0 || x == 4 || x == 8 || y == 4)
                    _sEntMan.SpawnEntity("WallSolid", Coords(grid, x, y));
            }

            _sEntMan.SpawnEntity("Table", Coords(grid, 1, 1));
            _sEntMan.SpawnEntity("Table", Coords(grid, 2, 1));
            _sEntMan.SpawnEntity("Chair", Coords(grid, 3, 3));
            _sEntMan.SpawnEntity("Rack", Coords(grid, 5, 1));
            _sEntMan.SpawnEntity("Bookshelf", Coords(grid, 7, 3));

            station = _sEntMan.SpawnEntity("MRTestCategoryStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            // 27 walls + 2 rooms * 9 tiles * 2 (enclosed) * 3 (full and pure category).
            Assert.That(_sScore.GetScore(station), Is.EqualTo(135f).Within(0.01f));

            var rooms = comp.LastResult!.Rooms;
            Assert.That(rooms.All(r => r.CategoryRecognized), Is.True);
            Assert.That(rooms.All(r => r.Neighbours.Count == 1 && r.Neighbours[0].Status == MRNeighbourStatus.NoPower), Is.True);

            _sEntMan.SpawnEntity("MRTestPoweredThing", Coords(grid, 2, 2));
            _sEntMan.SpawnEntity("MRTestPoweredThing", Coords(grid, 6, 2));
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            // MR. Both rooms powered: +15% for the pair, once even though checked from both sides.
            Assert.That(_sScore.GetScore(station), Is.EqualTo(27f + 108f * 1.15f).Within(0.01f));

            // MR. Mix room A with category B items: purity 4 / 8 = 0.5 < 0.6.
            _sEntMan.SpawnEntity("Rack", Coords(grid, 1, 3));
            _sEntMan.SpawnEntity("Bookshelf", Coords(grid, 2, 3));
        });

        await RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var comp = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, comp));

            // 27 walls + room A plain (9 * 2) + room B (9 * 2 * 3, no neighbour any more).
            Assert.That(_sScore.GetScore(station), Is.EqualTo(99f).Within(0.01f));

            var mixed = comp.LastResult!.Rooms.Single(r => !r.CategoryRecognized);
            Assert.That(mixed.Purity, Is.EqualTo(0.5f).Within(0.01f));
        });
    }

    private static EntityCoordinates Coords(EntityUid grid, int x, int y)
    {
        return new EntityCoordinates(grid, x + 0.5f, y + 0.5f);
    }
}
