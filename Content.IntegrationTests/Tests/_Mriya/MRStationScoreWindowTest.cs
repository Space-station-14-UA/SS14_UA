#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Shared._Mriya.StationScore;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Opens the construction terminal window on a connected client.
public sealed class MRStationScoreWindowTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = true,
    };

    [Test]
    [Description("The terminal window builds on the client and shows a state: sidebar, tabs with counters, every page.")]
    public async Task WindowShowsState()
    {
        await Client.WaitAssertion(() =>
        {
            var window = new Content.Client._Mriya.StationScore.MRStationScoreWindow();
            var state = new MRStationScoreBoundUserInterfaceState
            {
                HasStation = true,
                Score = 150,
                PreviousMilestone = 100,
                NextMilestone = 300,
                RewardCount = 1,
            };
            state.Hints.Add(new MRHintTaskData { Key = "test", Name = "mr-station-score-tab-current" });
            state.Rooms.Add(new MRRoomScoreData { Tiles = 12, Score = 40, Multiplier = 1.5f, LightsNeeded = 2 });
            window.UpdateState(state);
            window.OpenCentered();
            window.Close();
        });
    }

    [Test]
    [Description("The construction map window builds on the client: a room with a corridor and equipment, and no station.")]
    public async Task ConstructionMapShowsRoom()
    {
        await Client.WaitAssertion(() =>
        {
            var window = new Content.Client._Mriya.StationScore.UI.MRConstructionMapWindow();
            window.OpenCentered();

            var room = new MRRoomScoreData
            {
                Tiles = 8,
                Score = 18,
                Corridor = true,
                CorridorItems = 2,
                CorridorBonus = 0.1f,
                EquipmentFor = "mr-room-type-bar",
            };
            room.Equipment.Add(new MRMissingEquipmentData { Name = "mr-room-equipment-table", Needed = 2, Found = 1 });

            var state = new MRConstructionMapBoundUserInterfaceState();
            state.Rooms.Add(new MRMapRoomData { Tiles = { new Vector2i(0, 0) }, Walls = { new Vector2i(0, 1) }, Room = room });
            window.UpdateState(state);

            // MR. The panel of a room is what the map shows when you stand in it.
            var panel = new Content.Client._Mriya.StationScore.UI.MRRoomPanel();
            panel.ShowRoom(state.Settings, room);
            Assert.That(panel.ChildCount, Is.EqualTo(5));

            window.Close();
        });
    }
}
