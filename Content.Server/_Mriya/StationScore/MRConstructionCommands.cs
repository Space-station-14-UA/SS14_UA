using System.Globalization;
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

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
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}
