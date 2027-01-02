using System.Globalization;
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Mriya.StationScore.Commands;

/// <summary>
/// MR. Sets the station score by hand (all stations with a score), so milestones and rewards
/// can be checked quickly. "clear" returns to the calculated score.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRSetScoreCommand : LocalizedEntityCommands
{
    [Dependency] private MRStationScoreSystem _score = default!;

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

        var found = false;
        var query = EntityManager.EntityQueryEnumerator<MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            found = true;
            _score.SetAdminOverride((uid, comp), score);
            shell.WriteLine(Loc.GetString("cmd-mrsetscore-done",
                ("station", EntityManager.ToPrettyString(uid)),
                ("score", (MathF.Round(comp.Score) + 0f))));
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
