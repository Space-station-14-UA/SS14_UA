#nullable enable
using System;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Mriya.StationScore;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Cargo.Components;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Ladder version 2: one reward per milestone, untaken rewards come back, final fork, mixing, passive bonus.
public sealed class MRConstructionProgressTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Dirty = true,
    };

    [TestPrototypes]
    private const string Prototypes = @"
- type: mrStationScoreConfig
  id: MRTestProgressScore

- type: mrRoomType
  id: MRTestProgressRoom
  name: mr-room-type-bar
  equipment:
  - name: mr-room-equipment-table
    prototypes: [ TableBase ]

- type: mrConstructionReward
  id: MRTestRewardA
  name: mr-reward-bar
  description: mr-reward-bar-desc
  money: 5

- type: mrConstructionReward
  id: MRTestRewardB
  name: mr-reward-cafe
  description: mr-reward-cafe-desc
  money: 9

- type: mrConstructionReward
  id: MRTestRewardC
  name: mr-reward-theatre
  description: mr-reward-theatre-desc
  money: 2

- type: mrConstructionReward
  id: MRTestRewardD
  name: mr-reward-nightclub
  description: mr-reward-nightclub-desc
  money: 4
  requires: [ MRTestRewardC ]

- type: mrConstructionReward
  id: MRTestRewardE
  name: mr-reward-cleaning
  description: mr-reward-cleaning-desc
  money: 10

- type: mrConstructionReward
  id: MRTestRewardF
  name: mr-reward-decor
  description: mr-reward-decor-desc
  money: 20

- type: mrConstructionDirection
  id: MRTestDirectionA
  name: mr-direction-agrarian
  description: mr-direction-agrarian-desc
  advanceMoney: 50
  rooms:
  - roomType: MRTestProgressRoom
    factor: 2
  milestones:
  - threshold: 15
    exclusiveChoice: true
    choices: [ MRTestSubA, MRTestSubB ]

- type: mrConstructionDirection
  id: MRTestSubA
  name: mr-direction-agrarian-livestock
  description: mr-direction-agrarian-livestock-desc
  advanceMoney: 3
  milestones:
  - threshold: 20
    offer: [ MRTestRewardA, MRTestRewardB ]
  - threshold: 22
    offer: [ MRTestRewardA, MRTestRewardB, MRTestRewardC, MRTestRewardD ]

- type: mrConstructionDirection
  id: MRTestSubB
  name: mr-direction-agrarian-crops
  description: mr-direction-agrarian-crops-desc
  milestones:
  - threshold: 20
    offer: [ MRTestRewardE ]

- type: mrConstructionDirection
  id: MRTestDirectionB
  name: mr-direction-engineering
  description: mr-direction-engineering-desc

- type: mrConstructionProgression
  id: MRTestProgression
  mixStep: 10
  mixMode: Choice
  mixChoices: 2
  directions: [ MRTestDirectionA, MRTestDirectionB ]
  milestones:
  - threshold: 5
    money: 1
    offer: [ MRTestRewardE, MRTestRewardF ]
  - threshold: 10
    money: 100
    chooseDirection: true

- type: mrConstructionProgression
  id: MRTestInspectionProgression
  negativeCheck: true
  negativeWarningDelay: 600
  negativeInspectionDelay: 1800
  milestones:
  - threshold: 1000

- type: entity
  id: MRTestInspectionStation
  parent: [ BaseStation, BaseStationCargo ]
  components:
  - type: MRStationScore
    config: MRTestProgressScore
  - type: MRConstructionProgress
    progression: MRTestInspectionProgression

- type: entity
  id: MRTestProgressStation
  parent: [ BaseStation, BaseStationCargo ]
  components:
  - type: MRStationScore
    config: MRTestProgressScore
  - type: MRConstructionProgress
    progression: MRTestProgression

- type: mrConstructionReward
  id: MRTestHintRoomReward
  name: mr-reward-bar
  description: mr-reward-bar-desc
  roomType: MRTestProgressRoom

- type: mrConstructionReward
  id: MRTestHintPlainReward
  name: mr-reward-cafe
  description: mr-reward-cafe-desc

- type: mrConstructionReward
  id: MRTestHintTaskReward
  name: mr-reward-theatre
  description: mr-reward-theatre-desc
  tasks:
  - name: mr-hint-choose-direction
    conditions:
    - !type:MRHintDirectionCondition

- type: mrConstructionProgression
  id: MRTestHintProgression
  directions: [ MRTestDirectionB ]
  milestones:
  - threshold: 5
    tasks:
    - name: mr-hint-clean
      conditions:
      - !type:MRHintCleanCondition
    offer: [ MRTestHintRoomReward, MRTestHintPlainReward ]
  - threshold: 10
    offer: [ MRTestHintTaskReward ]
  - threshold: 20
    chooseDirection: true

- type: entity
  id: MRTestHintStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestProgressScore
  - type: MRConstructionProgress
    progression: MRTestHintProgression

- type: mrConstructionDirection
  id: MRTestColdDirection
  name: mr-direction-agrarian
  description: mr-direction-agrarian-desc
  passiveBonuses:
  - !type:MRColdStorageBonus
    name: mr-bonus-cold
    cap: 30
    perStorage: 20
    storages: [ LockerFreezer ]

- type: mrConstructionProgression
  id: MRTestColdProgression
  directions: [ MRTestColdDirection ]
  milestones:
  - threshold: 10
    chooseDirection: true

- type: entity
  id: MRTestColdStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestProgressScore
  - type: MRConstructionProgress
    progression: MRTestColdProgression
- type: mrConstructionDirection
  id: MRTestPowerDirection
  name: mr-direction-engineering
  description: mr-direction-engineering-desc
  passiveBonuses:
  - !type:MRPowerTypesBonus
    name: mr-bonus-power
    perType: 150
    minSupply: 1
    types:
    - name: mr-power-type-other
      prototypes: [ DebugGenerator ]

- type: mrConstructionProgression
  id: MRTestPowerProgression
  directions: [ MRTestPowerDirection ]
  milestones:
  - threshold: 10
    chooseDirection: true

- type: entity
  id: MRTestPowerStation
  parent: BaseStation
  components:
  - type: MRStationScore
    config: MRTestProgressScore
  - type: MRConstructionProgress
    progression: MRTestPowerProgression
";

    [SidedDependency(Side.Server)] private MRStationScoreSystem _sScore = default!;
    [SidedDependency(Side.Server)] private MRConstructionProgressSystem _sProgress = default!;
    [SidedDependency(Side.Server)] private IEntityManager _sEntMan = default!;
    [SidedDependency(Side.Server)] private ITileDefinitionManager _sTileDef = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _sMap = default!;
    [SidedDependency(Side.Server)] private ServerStationSystem _sStation = default!;

    [Test]
    [Description("One reward per milestone; untaken rewards come back; a final fork closes the other path; mixing offers untaken rewards every step until the pool is empty.")]
    public async Task LadderVersion2()
    {
        await Server.WaitAssertion(() =>
        {
            var station = _sEntMan.SpawnEntity("MRTestProgressStation", MapCoordinates.Nullspace);
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);
            var bank = _sEntMan.GetComponent<StationBankAccountComponent>(station);
            var start = bank.Accounts[bank.PrimaryAccount];

            // MR. Milestone money waits for the button; take it before checking the account.
            int Money()
            {
                _sProgress.ClaimRewards((station, progress), "test");
                return bank.Accounts[bank.PrimaryAccount] - start;
            }

            string[] Offered() => _sProgress.GetOfferedRewards(progress).Select(r => r.ID).ToArray();

            // MR. A console without access restrictions: anyone may choose.
            var console = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var user = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);

            // MR. Base milestone 5: guaranteed money and one of two rewards.
            _sScore.SetAdminOverride((station, score), 5);
            Assert.That(Offered(), Is.EquivalentTo(new[] { "MRTestRewardE", "MRTestRewardF" }));
            Assert.That(_sProgress.TryPickOption(station, user, console, "MRTestRewardF"));
            Assert.That(_sProgress.TryPickOption(station, user, console, "MRTestRewardE"), Is.False, "Exactly one per milestone.");
            Assert.That(Money(), Is.EqualTo(21));

            // MR. 10: direction choice; dropping and rising again gives nothing twice.
            _sScore.SetAdminOverride((station, score), 15);
            _sScore.SetAdminOverride((station, score), 3);
            _sScore.SetAdminOverride((station, score), 15);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(Money(), Is.EqualTo(121));
            Assert.That(progress.PendingChoices, Has.Count.EqualTo(2));

            // MR. Choose A: advance 50; its fork at 15 is reached at once and is final.
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirectionA"));
            Assert.That(_sProgress.GetRoomFactor(station, "MRTestProgressRoom"), Is.EqualTo(2f));
            Assert.That(Money(), Is.EqualTo(171));
            Assert.That(progress.PendingChoices.Select(p => p.Id), Is.EquivalentTo(new[] { "MRTestSubA", "MRTestSubB" }));
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestSubA"));
            Assert.That(progress.Closed.Select(c => c.Id), Is.EquivalentTo(new[] { "MRTestSubB" }));
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestSubB"), Is.False);
            Assert.That(Money(), Is.EqualTo(174));

            // MR. 20: pick A. The preview of 22 shows the untaken B and C; D needs C first.
            _sScore.SetAdminOverride((station, score), 20);
            Assert.That(Offered(), Is.EquivalentTo(new[] { "MRTestRewardA", "MRTestRewardB" }));
            Assert.That(_sProgress.TryPickOption(station, user, console, "MRTestRewardA"));
            Assert.That(Money(), Is.EqualTo(179));

            var ui = new Content.Shared._Mriya.StationScore.MRStationScoreBoundUserInterfaceState();
            var uiEvent = new MRStationScoreUiStateEvent(ui);
            _sEntMan.EventBus.RaiseLocalEvent(station, ref uiEvent);
            Assert.That(ui.NextMilestone, Is.EqualTo(22f));
            Assert.That(ui.NextOptions.Select(o => o.Id), Is.EquivalentTo(new[] { "MRTestRewardB", "MRTestRewardC" }));

            // MR. 22, the last milestone: B came back, A is not offered again.
            _sScore.SetAdminOverride((station, score), 22);
            Assert.That(Offered(), Is.EquivalentTo(new[] { "MRTestRewardB", "MRTestRewardC" }));
            Assert.That(_sProgress.TryPickOption(station, user, console, "MRTestRewardA"), Is.False);
            Assert.That(_sProgress.TryPickOption(station, user, console, "MRTestRewardC"));
            Assert.That(Money(), Is.EqualTo(181));
            Assert.That(progress.Active, Is.Null);
            Assert.That(progress.FinishedBranch?.Id, Is.EqualTo("MRTestSubA"));
            Assert.That(_sProgress.GetNextMilestone((station, progress)), Is.EqualTo(32f));

            // MR. Mixing: every 10 points from 22. Below the step nothing happens.
            _sScore.SetAdminOverride((station, score), 31);
            Assert.That(progress.PendingOffers, Is.Empty);

            // MR. 32: two random untaken rewards of the branch (B, and D now that C is taken).
            _sScore.SetAdminOverride((station, score), 32);
            Assert.That(progress.PendingOffers, Has.Count.EqualTo(1));
            Assert.That(progress.PendingOffers[0].Mix);
            Assert.That(Offered(), Is.EquivalentTo(new[] { "MRTestRewardB", "MRTestRewardD" }));
            Assert.That(_sProgress.TryPickOption(station, user, console, "MRTestRewardD"));
            Assert.That(Money(), Is.EqualTo(185));

            // MR. 42: only B is left. 52: the pool is empty, mixing stops.
            _sScore.SetAdminOverride((station, score), 42);
            Assert.That(Offered(), Is.EquivalentTo(new[] { "MRTestRewardB" }));
            Assert.That(_sProgress.TryPickOption(station, user, console, "MRTestRewardB"));
            Assert.That(Money(), Is.EqualTo(194));

            _sScore.SetAdminOverride((station, score), 52);
            Assert.That(progress.PendingOffers, Is.Empty);
            Assert.That(progress.MixDone);
            Assert.That(_sProgress.GetNextMilestone((station, progress)), Is.Null);

            // MR. The score drops and rises again: nothing is given twice, nothing is taken back.
            _sScore.SetAdminOverride((station, score), 0);
            _sScore.SetAdminOverride((station, score), 60);
            Assert.That(progress.PendingOffers, Is.Empty);
            Assert.That(Money(), Is.EqualTo(194));
            Assert.That(progress.Taken.Select(t => t.Id), Is.EquivalentTo(new[]
            {
                "MRTestRewardA", "MRTestRewardB", "MRTestRewardC", "MRTestRewardD", "MRTestRewardF",
            }));

            // MR. History: base reward, direction, path, then four branch rewards.
            Assert.That(progress.History.Select(h => h.Kind), Is.EqualTo(new[]
            {
                "mr-station-score-history-option",
                "mr-station-score-history-direction",
                "mr-station-score-history-subdirection",
                "mr-station-score-history-option",
                "mr-station-score-history-option",
                "mr-station-score-history-option",
                "mr-station-score-history-option",
            }));

            // MR. One branch per round: B is never offered.
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirectionB"), Is.False);
            Assert.That(_sProgress.GetSnapshots(station), Is.Not.Empty);

            var summary = new RoundEndTextAppendEvent();
            _sEntMan.EventBus.RaiseEvent(EventSource.Local, ref summary);
            Assert.That(summary.Text, Does.Contain("60"));
            Assert.That(summary.Text, Does.Contain("→"));
        });
    }

    [Test]
    [Description("The passive bonus of the chosen direction counts loose cold lockers on the station, up to its cap.")]
    public async Task PassiveBonusCountsColdStorage()
    {
        EntityUid station = default;

        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var grid = _sMap.CreateGridEntity(mapId);
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);
            for (var x = 0; x < 3; x++)
            {
                _sMap.SetTile(grid, new Vector2i(x, 0), steel);
                _sEntMan.SpawnEntity("LockerFreezer", new EntityCoordinates(grid, x + 0.5f, 0.5f));
            }

            station = _sEntMan.SpawnEntity("MRTestColdStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, grid);
        });

        await RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);

            _sScore.Recalculate((station, score));
            var before = score.Score;

            // MR. Reach the choice, choose, then return to the calculated score.
            _sScore.SetAdminOverride((station, score), 10);
            Assert.That(_sProgress.ChooseDirection((station, progress), "MRTestColdDirection", "test"));
            _sScore.SetAdminOverride((station, score), null);

            // MR. 3 lockers x 20 = 60, capped at 30.
            Assert.That(score.Score - before, Is.EqualTo(30f).Within(0.01f));
            Assert.That(score.LastResult!.PassiveBonuses, Has.Count.EqualTo(1));
            Assert.That(score.LastResult.PassiveBonuses[0].Count, Is.EqualTo(3));
        });
    }

    [Test]
    [Description("A generator counts for the power bonus only when it is wired and really gives power.")]
    public async Task PassiveBonusNeedsWiredGenerator()
    {
        EntityUid station = default;
        EntityUid grid = default;

        await Server.WaitPost(() =>
        {
            _sMap.CreateMap(out var mapId);
            var gridEnt = _sMap.CreateGridEntity(mapId);
            grid = gridEnt;
            var steel = new Tile(_sTileDef["FloorSteel"].TileId);
            for (var x = 0; x < 3; x++)
            {
                _sMap.SetTile(gridEnt, new Vector2i(x, 0), steel);
            }

            // MR. A generator alone: no cable, nothing to power.
            _sEntMan.SpawnEntity("DebugGenerator", new EntityCoordinates(gridEnt, 0.5f, 0.5f));
            station = _sEntMan.SpawnEntity("MRTestPowerStation", MapCoordinates.Nullspace);
            _sStation.AddGridToStation(station, gridEnt);
        });

        await RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);

            _sScore.SetAdminOverride((station, score), 10);
            Assert.That(_sProgress.ChooseDirection((station, progress), "MRTestPowerDirection", "test"));
            _sScore.SetAdminOverride((station, score), null);

            Assert.That(score.LastResult!.PassiveBonuses[0].Count, Is.EqualTo(0));

            // MR. Wire it to a machine that takes power.
            _sEntMan.SpawnEntity("CableHV", new EntityCoordinates(grid, 0.5f, 0.5f));
            _sEntMan.SpawnEntity("CableHV", new EntityCoordinates(grid, 1.5f, 0.5f));
            _sEntMan.SpawnEntity("DebugConsumer", new EntityCoordinates(grid, 1.5f, 0.5f));
        });

        await RunTicksSync(30);

        await Server.WaitAssertion(() =>
        {
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            _sScore.Recalculate((station, score));
            Assert.That(score.LastResult!.PassiveBonuses[0].Count, Is.EqualTo(1));
            Assert.That(score.LastResult.PassiveBonuses[0].Value, Is.EqualTo(150f).Within(0.01f));
        });
    }

    [Test]
    [Description("Below zero for 10 minutes: warning; restored in time: called off; 30 more minutes: the inspection comes. Fine and aid change the cargo account.")]
    public async Task InspectionBelowZero()
    {
        await Server.WaitAssertion(() =>
        {
            var station = _sEntMan.SpawnEntity("MRTestInspectionStation", MapCoordinates.Nullspace);
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);
            var bank = _sEntMan.GetComponent<StationBankAccountComponent>(station);
            var start = bank.Accounts[bank.PrimaryAccount];
            var ent = (station, progress);

            TimeSpan Min(double minutes) => TimeSpan.FromMinutes(minutes);

            // MR. Below zero, but not for 10 minutes yet.
            _sScore.SetAdminOverride((station, score), -50);
            _sProgress.UpdateInspection(ent, Min(0));
            _sProgress.UpdateInspection(ent, Min(9));
            Assert.That(progress.InspectionDue, Is.Null);

            // MR. Back to zero resets the timer: 10 minutes count again.
            _sScore.SetAdminOverride((station, score), 0);
            _sProgress.UpdateInspection(ent, Min(9.5));
            _sScore.SetAdminOverride((station, score), -50);
            _sProgress.UpdateInspection(ent, Min(10));
            _sProgress.UpdateInspection(ent, Min(19));
            Assert.That(progress.InspectionDue, Is.Null);

            // MR. 10 minutes below zero: warning, 30 minutes to restore.
            _sProgress.UpdateInspection(ent, Min(20));
            Assert.That(progress.InspectionDue, Is.EqualTo(Min(50)));

            // MR. Restored in time: the inspection is called off.
            _sScore.SetAdminOverride((station, score), 5);
            _sProgress.UpdateInspection(ent, Min(30));
            Assert.That(progress.InspectionDue, Is.Null);
            Assert.That(progress.InspectionCame, Is.False);

            // MR. Below zero again for 40 minutes: the inspection comes once.
            _sScore.SetAdminOverride((station, score), -50);
            _sProgress.UpdateInspection(ent, Min(40));
            _sProgress.UpdateInspection(ent, Min(50));
            Assert.That(progress.InspectionDue, Is.EqualTo(Min(80)));
            _sProgress.UpdateInspection(ent, Min(80));
            Assert.That(progress.InspectionCame);
            Assert.That(progress.InspectionDue, Is.Null);
            _sProgress.UpdateInspection(ent, Min(200));
            Assert.That(progress.InspectionDue, Is.Null, "No second warning in the same negative period.");

            // MR. Admin decisions: fine and aid.
            _sProgress.Fine(station, 300, "test");
            _sProgress.GiveAid(station, 100, new());
            Assert.That(bank.Accounts[bank.PrimaryAccount] - start, Is.EqualTo(-200));
        });
    }

    [Test]
    [Description("Hint tasks: clean up until the first milestone; then only the tasks of chosen rewards, each until it is done.")]
    public async Task HintTasksFromChoices()
    {
        await Server.WaitAssertion(() =>
        {
            var station = _sEntMan.SpawnEntity("MRTestHintStation", MapCoordinates.Nullspace);
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);

            string[] Hints()
            {
                var state = new MRStationScoreBoundUserInterfaceState { HasStation = true, Score = score.Score };
                var ev = new MRStationScoreUiStateEvent(state);
                _sEntMan.EventBus.RaiseLocalEvent(station, ref ev);
                return state.Hints.Select(h => h.Key).ToArray();
            }

            // MR. Before the first milestone: only "clean up".
            _sScore.SetAdminOverride((station, score), 1);
            Assert.That(Hints(), Is.EqualTo(new[] { "5:0" }));

            // MR. Milestone reached: "clean up" is gone; offered rewards give no tasks until one is picked.
            _sScore.SetAdminOverride((station, score), 5);
            Assert.That(Hints(), Is.Empty);
            Assert.That(_sProgress.PickOption((station, progress), "MRTestHintRoomReward", "test"));
            Assert.That(Hints(), Is.EqualTo(new[] { "reward:MRTestHintRoomReward:0" }), "Build the room of the picked reward.");

            // MR. Tasks add up with every pick and stay until done.
            _sScore.SetAdminOverride((station, score), 10);
            Assert.That(_sProgress.PickOption((station, progress), "MRTestHintTaskReward", "test"));
            Assert.That(Hints(), Is.EqualTo(new[] { "reward:MRTestHintRoomReward:0", "reward:MRTestHintTaskReward:0" }));

            // MR. Its condition met: shown done once, then gone for good.
            _sScore.SetAdminOverride((station, score), 20);
            Assert.That(_sProgress.ChooseDirection((station, progress), "MRTestDirectionB", "test"));
            Assert.That(Hints(), Is.EqualTo(new[] { "reward:MRTestHintRoomReward:0", "reward:MRTestHintTaskReward:0" }));
            Assert.That(Hints(), Is.EqualTo(new[] { "reward:MRTestHintRoomReward:0" }));
            Assert.That(Hints(), Does.Not.Contain("reward:MRTestHintPlainReward:0"));
        });
    }
}
