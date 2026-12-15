#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Mriya.StationScore;
using Content.Shared.Cargo.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Milestones: reward given once, never taken back, direction choice.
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

- type: mrConstructionDirection
  id: MRTestDirection
  name: mr-direction-engineering
  description: mr-direction-engineering-desc

- type: mrConstructionProgression
  id: MRTestProgression
  directions: [ MRTestDirection ]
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
    [Description("Milestone rewards are given once, are not taken back when the score drops, and the direction can be chosen once.")]
    public async Task MilestonesAndDirection()
    {
        await Server.WaitAssertion(() =>
        {
            var station = _sEntMan.SpawnEntity("MRTestProgressStation", MapCoordinates.Nullspace);
            var score = _sEntMan.GetComponent<MRStationScoreComponent>(station);
            var progress = _sEntMan.GetComponent<MRConstructionProgressComponent>(station);
            var bank = _sEntMan.GetComponent<StationBankAccountComponent>(station);
            var startMoney = bank.Accounts[bank.PrimaryAccount];

            _sScore.SetAdminOverride((station, score), 15);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0 }));
            Assert.That(progress.ChoicePending);
            Assert.That(bank.Accounts[bank.PrimaryAccount], Is.EqualTo(startMoney + 100));

            // MR. Score drops: the reward stays, nothing is given again.
            _sScore.SetAdminOverride((station, score), 5);
            _sScore.SetAdminOverride((station, score), 15);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0 }));
            Assert.That(bank.Accounts[bank.PrimaryAccount], Is.EqualTo(startMoney + 100));

            _sScore.SetAdminOverride((station, score), 25);
            Assert.That(progress.Reached, Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(bank.Accounts[bank.PrimaryAccount], Is.EqualTo(startMoney + 1100));

            // MR. A console without access restrictions: anyone may choose.
            var console = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var user = _sEntMan.SpawnEntity(null, MapCoordinates.Nullspace);

            Assert.That(_sProgress.TryChooseDirection(station, user, console, "NotADirection"), Is.False);
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirection"));
            Assert.That(progress.Direction?.Id, Is.EqualTo("MRTestDirection"));
            Assert.That(progress.ChoicePending, Is.False);
            Assert.That(_sProgress.TryChooseDirection(station, user, console, "MRTestDirection"), Is.False);

            Assert.That(_sProgress.GetLog(station), Has.Count.EqualTo(3));
        });
    }
}
