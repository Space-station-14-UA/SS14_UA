using Content.Shared.GameTicking.Rules;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Robust.Shared.Configuration;

namespace Content.Server._Mriya.GreatConstruction;

/// <summary>
/// MR. Framework of the "Great Construction" mode.
/// Disables the automatic emergency shuttle call for the duration of the round,
/// so the round only ends when the crew decides to call evacuation.
/// </summary>
public sealed partial class MRGreatConstructionRuleSystem : GameRuleSystem<MRGreatConstructionRuleComponent>
{
    [Dependency] private IConfigurationManager _cfg = default!;

    public override void Initialize()
    {
        base.Initialize();

        // MR. Rule entities may be deleted on restart without Ended being raised, so restore here too.
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestartCleanup);
    }

    protected override void Started(Entity<MRGreatConstructionRuleComponent, GameRuleComponent> rule, ref GameRuleStartedEvent args)
    {
        base.Started(rule, ref args);

        // MR. A value of 0 disables the automatic shuttle call (see RoundEndSystem.Update).
        rule.Comp1.PreviousAutoCallTime ??= _cfg.GetCVar(CCVars.EmergencyShuttleAutoCallTime);
        _cfg.SetCVar(CCVars.EmergencyShuttleAutoCallTime, 0);
    }

    protected override void Ended(Entity<MRGreatConstructionRuleComponent> rule, ref GameRuleEndedEvent args)
    {
        base.Ended(rule, ref args);
        RestoreAutoCall(rule.Comp);
    }

    private void OnRoundRestartCleanup(RoundRestartCleanupEvent ev)
    {
        var query = EntityQueryEnumerator<MRGreatConstructionRuleComponent>();
        while (query.MoveNext(out var comp))
        {
            RestoreAutoCall(comp);
        }
    }

    private void RestoreAutoCall(MRGreatConstructionRuleComponent comp)
    {
        if (comp.PreviousAutoCallTime is not { } previous)
            return;

        _cfg.SetCVar(CCVars.EmergencyShuttleAutoCallTime, previous);
        comp.PreviousAutoCallTime = null;
    }
}
