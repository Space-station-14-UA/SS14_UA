#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Shared._Mriya.StationScore;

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
}
