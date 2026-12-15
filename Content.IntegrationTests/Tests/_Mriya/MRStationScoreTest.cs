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
  tileSoftCap: 100000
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

- type: entity
  id: MRTestScoreStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestScore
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
}
