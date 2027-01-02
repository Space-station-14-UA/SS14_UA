using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Mriya.StationScore.Commands;

/// <summary>
/// MR. Inspection decision: command is dismissed and the round ends.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRDismissCommandCommand : LocalizedEntityCommands
{
    [Dependency] private MRConstructionProgressSystem _progress = default!;

    public override string Command => "mrdismisscommand";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var reason = args.Length > 0 ? string.Join(' ', args) : Loc.GetString("mr-construction-inspection-default-reason");
        var query = EntityManager.EntityQueryEnumerator<MRConstructionProgressComponent>();
        if (!query.MoveNext(out var uid, out _))
        {
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
            return;
        }

        _progress.DismissCommand(uid, reason);
    }
}
