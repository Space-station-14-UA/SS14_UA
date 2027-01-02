using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore.Commands;

/// <summary>
/// MR. Inspection decision: aid with money and things (entity prototypes) at the reward point.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRAidCommand : LocalizedEntityCommands
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private MRConstructionProgressSystem _progress = default!;

    public override string Command => "mraid";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1 || !int.TryParse(args[0], out var money) || money < 0)
        {
            shell.WriteError(Loc.GetString("cmd-mraid-invalid"));
            return;
        }

        var spawns = new List<EntProtoId>();
        foreach (var id in args[1..])
        {
            if (!_proto.HasIndex<EntityPrototype>(id))
            {
                shell.WriteError(Loc.GetString("cmd-mraid-unknown", ("id", id)));
                return;
            }

            spawns.Add(id);
        }

        var found = false;
        var query = EntityManager.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            found = true;
            _progress.GiveAid(uid, money, spawns);
            shell.WriteLine(Loc.GetString("cmd-mraid-done", ("station", EntityManager.ToPrettyString(uid))));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length > 1
            ? CompletionResult.FromHintOptions(CompletionHelper.PrototypeIDs<EntityPrototype>(), Loc.GetString("cmd-mraid-hint-item"))
            : CompletionResult.FromHint(Loc.GetString("cmd-mraid-hint-money"));
    }
}
