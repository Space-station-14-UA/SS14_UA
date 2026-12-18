#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Mriya.StationScore;
using Content.Shared.Cargo.Components;
using Content.Shared.GameTicking;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Milestones and the direction tree: one-time rewards, advance, fork, end of the ladder, snapshots.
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

- type: mrConstructionDirection
  id: MRTestDirectionA
  name: mr-direction-engineering
  description: mr-direction-engineering-desc
  advanceMoney: 50
  rooms:
  - roomType: MRTestProgressRoom
    factor: 2
  milestones:
  - threshold: 15
    money: 7
    choices: [ MRTestSubA ]

- type: mrConstructionDirection
  id: MRTestSubA
  name: mr-direction-engineering-energy
  description: mr-direction-engineering-energy-desc
  milestones:
  - threshold: 20
    money: 3
    options:
    - id: small
      name: mr-option-grant-1
      description: mr-option-grant-1-desc
      money: 5
    - id: big
      name: mr-option-grant-4
      description: mr-option-grant-4-desc
      money: 9

- type: mrConstructionDirection
  id: MRTestDirectionB
  name: mr-direction-agrarian
  description: mr-direction-agrarian-desc

- type: mrConstructionProgression
  id: MRTestProgression
  directions: [ MRTestDirectionA, MRTestDirectionB ]
  milestones:
  - threshold: 10
    money: 100
    chooseDirection: true
  - threshold: 20
    money: 1000

- type: entity
  id: MRTestProgressStation
  parent: [ BaseStation, BaseStationCargo ]
  components:
  - type: MRStationScore
    config: MRTestProgressScore
  - type: MRConstructionProgress
    progression: MRTestProgression
";

    [SidedDependency(Side.Server)] private MRStationScoreSystem _sScore = default!;
    [SidedDependency(Side.Server)] private MRConstructionProgressSystem _sProgress = default!;
    [SidedDependency(Side.Server)] private IEntityManager _sEntMan = default!;

    [Test]
    [Description("Rewards are given once and kept; choosing a direction gives an advance and room tasks; branch thresholds are absolute; a fork offers sub-directions; the ladder ends with the branch.")]
    public async Task DirectionTree()
    {
        await Server.WaitAssertion(() =>
        {
            var station = _sEntMan.SpawnEntity("MRTestProgressStation", MapCoordinates.Nullspace);
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);
            var bank = _sEntMan.GetComponent<StationBankAccountComponent>(station);
            var start = bank.Accounts[bank.PrimaryAccount];

            // MR. Rewards wait on the terminal; take them before checking the account.
            int Money()
            {
                _sProgress.ClaimRewards((station, progress), "test");
                return bank.Accounts[bank.PrimaryAccount] - start;
            }

            // MR. A console without access restrictions: anyone may choose.
            var console = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var user = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);

            _sScore.SetAdminOverride((station, score), 15);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0 }));
            Assert.That(progress.PendingRewards, Has.Count.EqualTo(1));
            Assert.That(bank.Accounts[bank.PrimaryAccount], Is.EqualTo(start), "The reward waits for the button.");
            Assert.That(progress.PendingChoices, Has.Count.EqualTo(2));
            Assert.That(Money(), Is.EqualTo(100));

            // MR. Score drops and rises again: nothing is given twice, nothing is taken back.
            _sScore.SetAdminOverride((station, score), 5);
            _sScore.SetAdminOverride((station, score), 15);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0 }));
            Assert.That(progress.PendingRewards, Is.Empty);
            Assert.That(Money(), Is.EqualTo(100));

            Assert.That(_sProgress.TryChooseDirection(station, user, console, "NotADirection"), Is.False);
            Assert.That(_sProgress.GetRoomFactor(station, "MRTestProgressRoom"), Is.EqualTo(1f));

            // MR. Choose A: advance 50, room task; score 15 already reaches A's fork at 15 (+7).
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirectionA"));
            Assert.That(_sProgress.GetRoomFactor(station, "MRTestProgressRoom"), Is.EqualTo(2f));
            Assert.That(Money(), Is.EqualTo(157));
            Assert.That(progress.Active, Is.Null);
            Assert.That(progress.PendingChoices.Select(p => p.Id), Is.EquivalentTo(new[] { "MRTestSubA" }));

            // MR. The sub-direction's milestone is at 20 (absolute).
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestSubA"));
            Assert.That(progress.Active?.Id, Is.EqualTo("MRTestSubA"));
            Assert.That(Money(), Is.EqualTo(157));

            // MR. The "next stage" tab shows the sub-branch milestone at 20 with its two reward variants.
            var ui = new Content.Shared._Mriya.StationScore.MRStationScoreBoundUserInterfaceState { NextMilestone = 20 };
            var uiEvent = new MRStationScoreUiStateEvent(ui);
            _sEntMan.EventBus.RaiseLocalEvent(station, ref uiEvent);
            Assert.That(ui.NextOptions.Select(o => o.Id), Is.EquivalentTo(new[] { "small", "big" }));
            Assert.That(ui.NextMoney, Is.EqualTo(1003));

            // MR. 19: below the next milestones, nothing happens.
            _sScore.SetAdminOverride((station, score), 19);
            Assert.That(Money(), Is.EqualTo(157));

            // MR. 25: base milestone 20 (+1000) and the sub-branch milestone 20 (+3) finish the branch.
            _sScore.SetAdminOverride((station, score), 25);
            Assert.That(Money(), Is.EqualTo(1160));
            Assert.That(progress.Active, Is.Null);

            // MR. The sub-branch milestone waits for a reward variant; the pick gives it right away, once.
            Assert.That(progress.PendingOptions, Has.Count.EqualTo(1));
            Assert.That(_sProgress.TryPickOption(station, user, console, "missing"), Is.False);
            Assert.That(_sProgress.TryPickOption(station, user, console, "big"));
            Assert.That(Money(), Is.EqualTo(1169));
            Assert.That(progress.PendingOptions, Is.Empty);
            Assert.That(_sProgress.TryPickOption(station, user, console, "small"), Is.False);

            // MR. History: direction, sub-direction, reward variant.
            Assert.That(progress.History.Select(h => h.Kind), Is.EqualTo(new[]
            {
                "mr-station-score-history-direction",
                "mr-station-score-history-subdirection",
                "mr-station-score-history-option",
            }));

            // MR. offerRemainingDirections is off: the ladder ends, B is not offered.
            Assert.That(progress.PendingChoices, Is.Empty);
            Assert.That(progress.Chosen, Has.Count.EqualTo(2));
            Assert.That(_sProgress.GetDirection(station)?.Id, Is.EqualTo("MRTestDirectionA"));
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirectionB"), Is.False);

            // MR. The first calculation saved a score snapshot for the round summary.
            Assert.That(_sProgress.GetSnapshots(station), Is.Not.Empty);

            // MR. The round summary lists the final score and the chosen path.
            var summary = new RoundEndTextAppendEvent();
            _sEntMan.EventBus.RaiseEvent(EventSource.Local, ref summary);
            Assert.That(summary.Text, Does.Contain("25"));
            Assert.That(summary.Text, Does.Contain("→"));
        });
    }
}
