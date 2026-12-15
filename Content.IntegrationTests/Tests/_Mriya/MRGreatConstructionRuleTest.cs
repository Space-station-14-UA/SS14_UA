#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.GameTicking;
using Content.Shared.CCVar;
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

    [Test]
    [Description("The Great Construction rule turns off the shuttle auto-call while active and restores it when ended.")]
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
            _sGameTicker.ClearGameRules();
            Assert.That(_sCfg.GetCVar(CCVars.EmergencyShuttleAutoCallTime), Is.EqualTo(original));
        });
    }
}
