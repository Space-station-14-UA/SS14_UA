using Content.Shared._Mriya.StationScore;
using Content.Shared.Cargo.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Check below zero (DESIGN.md 4.2). If the score stays below zero for a while, the station is warned
/// that the crew damaged the equipment it was given; if it is not restored in time, the inspection comes:
/// admins get a notice with commands (fine, aid, dismissal of command). There is no automatic punishment.
/// </summary>
public sealed partial class MRConstructionProgressSystem
{
    public void UpdateInspection(Entity<MRConstructionProgressComponent> ent, TimeSpan now)
    {
        var progression = _proto.Index(ent.Comp.Progression);
        if (!progression.NegativeCheck || !TryComp<MRStationScoreComponent>(ent, out var score))
            return;

        var comp = ent.Comp;
        if (score.Score >= 0)
        {
            // MR. Back to zero or above: the timer starts again; a pending inspection is called off.
            comp.NegativeSince = null;
            comp.InspectionCame = false;
            if (comp.InspectionDue != null)
            {
                comp.InspectionDue = null;
                Announce(ent, Loc.GetString("mr-construction-inspection-cancelled"));
                AddLog(ent, Loc.GetString("mr-construction-log-inspection-cancelled"));
            }

            return;
        }

        comp.NegativeSince ??= now;
        if (comp.InspectionCame)
            return;

        if (comp.InspectionDue == null)
        {
            if (now - comp.NegativeSince < progression.NegativeWarningDelay)
                return;

            comp.InspectionDue = now + progression.NegativeInspectionDelay;
            var minutes = (int) Math.Round(progression.NegativeInspectionDelay.TotalMinutes);
            Announce(ent, Loc.GetString("mr-construction-inspection-warning", ("minutes", minutes)));
            AddLog(ent, Loc.GetString("mr-construction-log-inspection-warning",
                ("score", MRNumberFormat.Format(score.Score)), ("minutes", minutes)));
            return;
        }

        if (now < comp.InspectionDue)
            return;

        comp.InspectionDue = null;
        comp.InspectionCame = true;
        Announce(ent, Loc.GetString("mr-construction-inspection-arrived"));
        AddLog(ent, Loc.GetString("mr-construction-log-inspection-arrived", ("score", MRNumberFormat.Format(score.Score))));
        _chatManager.SendAdminAlert(Loc.GetString("mr-construction-inspection-admin",
            ("station", Name(ent)),
            ("score", MRNumberFormat.Format(score.Score))));
    }

    /// <summary>
    /// MR. Admin decision after the inspection: fine from the cargo account.
    /// </summary>
    public void Fine(EntityUid station, int amount, string reason)
    {
        if (TryComp<StationBankAccountComponent>(station, out var bank))
            _cargo.UpdateBankAccount((station, bank), -amount, bank.PrimaryAccount);

        Announce(station, Loc.GetString("mr-construction-inspection-fine",
            ("money", MRNumberFormat.Format(amount)), ("reason", reason)));
        if (TryComp<MRConstructionProgressComponent>(station, out var comp))
            AddLog((station, comp), Loc.GetString("mr-construction-log-inspection-fine", ("money", MRNumberFormat.Format(amount))));
    }

    /// <summary>
    /// MR. Admin decision after the inspection: aid with money and things at the reward point.
    /// </summary>
    public void GiveAid(EntityUid station, int money, List<EntProtoId> spawns)
    {
        GiveReward(station, money, spawns);
        Announce(station, Loc.GetString("mr-construction-inspection-aid",
            ("money", money), ("moneyText", MRNumberFormat.Format(money)), ("count", spawns.Count)));
        if (TryComp<MRConstructionProgressComponent>(station, out var comp))
            AddLog((station, comp), Loc.GetString("mr-construction-log-inspection-aid",
                ("money", MRNumberFormat.Format(money)), ("count", spawns.Count)));
    }

    /// <summary>
    /// MR. Admin decision after the inspection: command is dismissed and the round ends.
    /// </summary>
    public void DismissCommand(EntityUid station, string reason)
    {
        var text = Loc.GetString("mr-construction-inspection-dismissed", ("reason", reason));
        Announce(station, text);
        if (TryComp<MRConstructionProgressComponent>(station, out var comp))
            AddLog((station, comp), Loc.GetString("mr-construction-log-inspection-dismissed"));
        _ticker.EndRound(text);
    }
}
