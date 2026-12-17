using System.Linq;
using System.Globalization;
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Testing: sets the station score (all stations with a score), so milestones and rewards
/// can be checked quickly. "clear" returns to the calculated score.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRSetScoreCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrsetscore";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        float? score = null;
        if (args[0] != "clear")
        {
            if (!float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                shell.WriteError(Loc.GetString("cmd-mrsetscore-invalid"));
                return;
            }

            score = value;
        }

        var system = _entMan.System<MRStationScoreSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            found = true;
            system.SetAdminOverride((uid, comp), score);
            shell.WriteLine(Loc.GetString("cmd-mrsetscore-done",
                ("station", _entMan.ToPrettyString(uid)),
                ("score", MathF.Round(comp.Score))));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHint(Loc.GetString("cmd-mrsetscore-hint"))
            : CompletionResult.Empty;
    }
}

/// <summary>
/// MR. Prints the construction event log: milestones, rewards, chosen direction.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRConstructionLogCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrconstructionlog";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var scoreSystem = _entMan.System<MRStationScoreSystem>();
        var progress = _entMan.System<MRConstructionProgressSystem>();
        var found = false;

        var query = _entMan.EntityQueryEnumerator<MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            found = true;
            shell.WriteLine(Loc.GetString("cmd-mrconstructionlog-header",
                ("station", _entMan.ToPrettyString(uid)),
                ("score", MathF.Round(scoreSystem.GetScore(uid)))));

            foreach (var entry in progress.GetLog(uid))
            {
                shell.WriteLine($"[{entry.Time:hh\\:mm\\:ss}] {entry.Text}");
            }

            // MR. Score over time.
            shell.WriteLine(Loc.GetString("cmd-mrconstructionlog-snapshots"));
            foreach (var snapshot in progress.GetSnapshots(uid))
            {
                shell.WriteLine($"[{snapshot.Time:hh\\:mm\\:ss}] {MathF.Round(snapshot.Score)}");
            }
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Testing: sets the score to the threshold of base milestone N (1 = first), so its reward,
/// the direction choice and the branch milestones up to it happen as in a real round.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRSetMilestoneCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public override string Command => "mrsetmilestone";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1 || !int.TryParse(args[0], out var number))
        {
            shell.WriteError(Loc.GetString("cmd-mrsetmilestone-help"));
            return;
        }

        var system = _entMan.System<MRStationScoreSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRStationScoreComponent, MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out var score, out var progress))
        {
            found = true;
            var milestones = _proto.Index(progress.Progression).Milestones;
            if (number < 1 || number > milestones.Count)
            {
                shell.WriteError(Loc.GetString("cmd-mrsetmilestone-range", ("max", milestones.Count)));
                return;
            }

            system.SetAdminOverride((uid, score), milestones[number - 1].Threshold);
            shell.WriteLine(Loc.GetString("cmd-mrsetscore-done",
                ("station", _entMan.ToPrettyString(uid)),
                ("score", MathF.Round(score.Score))));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHint(Loc.GetString("cmd-mrsetmilestone-hint"))
            : CompletionResult.Empty;
    }
}

/// <summary>
/// MR. Testing: chooses one of the directions offered right now, as if command chose it on the terminal.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRChooseDirectionCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrchoosedirection";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("cmd-mrchoosedirection-help"));
            return;
        }

        var progress = _entMan.System<MRConstructionProgressSystem>();
        var scores = _entMan.System<MRStationScoreSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            found = true;
            var offered = string.Join(", ", comp.PendingChoices.Select(c => c.Id));
            if (!progress.ChooseDirection((uid, comp), args[0], shell.Player?.Name ?? "admin"))
            {
                shell.WriteError(Loc.GetString("cmd-mrchoosedirection-not-offered",
                    ("offered", offered.Length > 0 ? offered : "-")));
                continue;
            }

            scores.RefreshConsoles(uid);
            shell.WriteLine(Loc.GetString("cmd-mrchoosedirection-done", ("direction", args[0])));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length != 1)
            return CompletionResult.Empty;

        var options = new List<string>();
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out _, out var comp))
        {
            options.AddRange(comp.PendingChoices.Select(c => c.Id));
        }

        return CompletionResult.FromHintOptions(options, Loc.GetString("cmd-mrchoosedirection-hint"));
    }
}

/// <summary>
/// MR. Testing: picks a reward variant of the direction milestone waiting on the terminal.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRPickOptionCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public override string Command => "mrpickoption";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("cmd-mrpickoption-help"));
            return;
        }

        var progress = _entMan.System<MRConstructionProgressSystem>();
        var scores = _entMan.System<MRStationScoreSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            found = true;
            var offered = string.Join(", ", Offered(comp));
            if (!progress.PickOption((uid, comp), args[0], shell.Player?.Name ?? "admin"))
            {
                shell.WriteError(Loc.GetString("cmd-mrpickoption-not-offered",
                    ("offered", offered.Length > 0 ? offered : "-")));
                continue;
            }

            scores.RefreshConsoles(uid);
            shell.WriteLine(Loc.GetString("cmd-mrpickoption-done", ("option", args[0])));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length != 1)
            return CompletionResult.Empty;

        var options = new List<string>();
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out _, out var comp))
        {
            options.AddRange(Offered(comp));
        }

        return CompletionResult.FromHintOptions(options, Loc.GetString("cmd-mrpickoption-hint"));
    }

    private IEnumerable<string> Offered(MRConstructionProgressComponent comp)
    {
        if (comp.PendingOptions.Count == 0)
            return [];

        var pending = comp.PendingOptions[0];
        return _proto.Index(pending.Direction).Milestones[pending.Milestone].Options.Select(o => o.Id);
    }
}
