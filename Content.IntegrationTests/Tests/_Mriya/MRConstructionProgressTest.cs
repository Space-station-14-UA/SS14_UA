#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Mriya.StationScore;
using Content.Shared.Cargo.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Milestones and the direction tree: one-time rewards, advance, fork, next branch.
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
  - threshold: 5
    money: 7
    choices: [ MRTestSubA ]

- type: mrConstructionDirection
  id: MRTestSubA
  name: mr-direction-engineering-energy
  description: mr-direction-engineering-energy-desc
  milestones:
  - threshold: 5
    money: 3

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
    [Description("Rewards are given once and kept; choosing a direction gives an advance and room tasks; forks and finished branches offer the next choice.")]
    public async Task DirectionTree()
    {
        await Server.WaitAssertion(() =>
        {
            var station = _sEntMan.SpawnEntity("MRTestProgressStation", MapCoordinates.Nullspace);
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);
            var bank = _sEntMan.GetComponent<StationBankAccountComponent>(station);
            var start = bank.Accounts[bank.PrimaryAccount];
            int Money() => bank.Accounts[bank.PrimaryAccount] - start;

            // MR. A console without access restrictions: anyone may choose.
            var console = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var user = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);

            _sScore.SetAdminOverride((station, score), 15);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0 }));
            Assert.That(progress.PendingChoices, Has.Count.EqualTo(2));
            Assert.That(Money(), Is.EqualTo(100));

            // MR. Score drops and rises again: nothing is given twice, nothing is taken back.
            _sScore.SetAdminOverride((station, score), 5);
            _sScore.SetAdminOverride((station, score), 15);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0 }));
            Assert.That(Money(), Is.EqualTo(100));

            Assert.That(_sProgress.TryChooseDirection(station, user, console, "NotADirection"), Is.False);
            Assert.That(_sProgress.GetRoomFactor(station, "MRTestProgressRoom"), Is.EqualTo(1f));

            // MR. Choose A at base 10: advance 50, room task; score 15 >= 10 + 5 reaches the fork (+7).
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirectionA"));
            Assert.That(_sProgress.GetRoomFactor(station, "MRTestProgressRoom"), Is.EqualTo(2f));
            Assert.That(Money(), Is.EqualTo(157));
            Assert.That(progress.Active, Is.Null);
            Assert.That(progress.PendingChoices.Select(p => p.Id), Is.EquivalentTo(new[] { "MRTestSubA" }));

            // MR. Sub-direction starts at 15; its milestone is at 20.
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestSubA"));
            Assert.That(progress.Active?.Id, Is.EqualTo("MRTestSubA"));
            Assert.That(Money(), Is.EqualTo(157));

            // MR. 25: base milestone 20 (+1000) and the sub-branch milestone (+3) finish the branch.
            _sScore.SetAdminOverride((station, score), 25);
            Assert.That(Money(), Is.EqualTo(1160));
            Assert.That(progress.Active, Is.Null);
            Assert.That(progress.PendingChoices.Select(p => p.Id), Is.EquivalentTo(new[] { "MRTestDirectionB" }));

            // MR. B has no milestones: finished at once, nothing left to offer.
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirectionB"));
            Assert.That(progress.PendingChoices, Is.Empty);
            Assert.That(progress.Chosen, Has.Count.EqualTo(3));
            Assert.That(_sProgress.GetDirection(station)?.Id, Is.EqualTo("MRTestDirectionA"));
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirectionB"), Is.False);
        });
    }
}
