#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using System.Collections.Generic;
using Content.Server.GameTicking;
using Content.Shared.CCVar;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Mriya;

// MR. Checks the "Great Construction" rule disables the automatic evacuation call and restores it afterwards.
public sealed class MRGreatConstructionRuleTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Dirty = true,
    };

    private static readonly EntProtoId Rule = "MRGreatConstructionRule";

    [SidedDependency(Side.Server)] private ServerGameTicker _sGameTicker = null!;
    [SidedDependency(Side.Server)] private IConfigurationManager _sCfg = null!;
    [SidedDependency(Side.Server)] private IPrototypeManager _sProto = null!;
    [SidedDependency(Side.Server)] private IEntityManager _sEntMan = null!;

    [Test]
    [Description("The Great Construction rule turns off the shuttle auto-call and forces its starter map while active, and restores the auto-call when ended.")]
    public async Task AutoCallDisabledWhileActive()
    {
        var original = 0;

        await Server.WaitAssertion(() =>
        {
            _sCfg.SetCVar(CCVars.EmergencyShuttleAutoCallTime, 90);
            original = _sCfg.GetCVar(CCVars.EmergencyShuttleAutoCallTime);

            _sGameTicker.AddGameRule(Rule);
            _sGameTicker.StartGamePresetRules();
        });

        await RunTicksSync(3);

        await Server.WaitAssertion(() =>
        {
            Assert.That(_sCfg.GetCVar(CCVars.EmergencyShuttleAutoCallTime), Is.Zero);

            // MR. Whatever map was selected, the starter station must be loaded instead.
            var ev = new LoadingMapsEvent(new List<GameMapPrototype> { _sProto.Index<GameMapPrototype>("Saltern") });
            _sEntMan.EventBus.RaiseEvent(EventSource.Local, ev);
            Assert.That(ev.Maps, Has.Count.EqualTo(1));
            Assert.That(ev.Maps[0].ID, Is.EqualTo("MRGreatConstructionOutpost"));

            _sGameTicker.ClearGameRules();
            Assert.That(_sCfg.GetCVar(CCVars.EmergencyShuttleAutoCallTime), Is.EqualTo(original));
        });
    }
}
