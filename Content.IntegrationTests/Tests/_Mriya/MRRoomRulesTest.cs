#nullable enable
using System.Collections.Generic;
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

// MR. Checks the room rules of the station score: corridors and the room type a room takes.
// Room types MRTestRoom (tables) and MRTestRoomB (chairs) are in MRStationScoreTest.
public sealed class MRRoomRulesTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Dirty = true,
    };

    [TestPrototypes]
    private const string Prototypes = @"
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
