using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Mriya.StationScore.Commands;

/// <summary>
/// MR. Inspection decision: fines the station from the cargo account and announces it to the crew.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRFineCommand : LocalizedEntityCommands
{
    [Dependency] private MRConstructionProgressSystem _progress = default!;

    public override string Command => "mrfine";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1 || !int.TryParse(args[0], out var amount) || amount <= 0)
        {
            shell.WriteError(Loc.GetString("cmd-mrfine-invalid"));
            return;
        }

        var reason = args.Length > 1 ? string.Join(' ', args[1..]) : Loc.GetString("mr-construction-inspection-default-reason");
        var found = false;
        var query = EntityManager.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            found = true;
            _progress.Fine(uid, amount, reason);
            shell.WriteLine(Loc.GetString("cmd-mrfine-done", ("station", EntityManager.ToPrettyString(uid)), ("money", amount)));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}
