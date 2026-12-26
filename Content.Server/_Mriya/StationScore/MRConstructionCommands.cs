using System.Linq;
using System.Globalization;
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Timing;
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
                shell.WriteLine($"[{snapshot.Time:hh\\:mm\\:ss}] {(MathF.Round(snapshot.Score) + 0f)}");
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
                ("score", (MathF.Round(score.Score) + 0f))));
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
        return _entMan.System<MRConstructionProgressSystem>().GetOfferedRewards(comp).Select(r => r.ID);
    }
}

/// <summary>
/// MR. Testing: sets the score to the next goal (base milestone, branch milestone or mix step),
/// so the milestone happens as in a real round.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRNextMilestoneCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrnextmilestone";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var scores = _entMan.System<MRStationScoreSystem>();
        var progress = _entMan.System<MRConstructionProgressSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRStationScoreComponent, MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out var score, out var comp))
        {
            found = true;
            if (progress.GetNextMilestone((uid, comp)) is not { } next)
            {
                shell.WriteError(Loc.GetString("cmd-mrnextmilestone-none"));
                continue;
            }

            scores.SetAdminOverride((uid, score), next);
            shell.WriteLine(Loc.GetString("cmd-mrsetscore-done",
                ("station", _entMan.ToPrettyString(uid)),
                ("score", (MathF.Round(score.Score) + 0f))));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Testing: shows the reward pool of the current branch (what mixing takes from),
/// what is taken, what waits on the terminal, and closed directions.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRConstructionPoolCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public override string Command => "mrconstructionpool";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var progress = _entMan.System<MRConstructionProgressSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            found = true;
            shell.WriteLine(Loc.GetString("cmd-mrconstructionpool-header", ("station", _entMan.ToPrettyString(uid))));

            var waiting = comp.PendingOffers.SelectMany(o => o.Rewards).ToHashSet();
            if (progress.GetPoolBranch(comp) is { } branch)
            {
                shell.WriteLine(Loc.GetString("cmd-mrconstructionpool-branch",
                    ("branch", Loc.GetString(_proto.Index(branch).Name)),
                    ("mix", comp.MixReached),
                    ("done", comp.MixDone ? 1 : 0)));

                foreach (var id in progress.GetBranchPool(branch))
                {
                    var reward = _proto.Index(id);
                    var status = progress.IsTaken(comp, id) ? "taken"
                        : !progress.IsAvailable(comp, id) ? "locked"
                        : waiting.Contains(id) ? "waiting"
                        : "free";
                    shell.WriteLine(Loc.GetString("cmd-mrconstructionpool-row",
                        ("status", status),
                        ("id", id.Id),
                        ("name", Loc.GetString(reward.Name)),
                        ("money", reward.Money)));
                }
            }
            else
            {
                shell.WriteLine(Loc.GetString("cmd-mrconstructionpool-no-branch"));
            }

            shell.WriteLine(Loc.GetString("cmd-mrconstructionpool-taken",
                ("list", comp.Taken.Count > 0 ? string.Join(", ", comp.Taken.Select(t => t.Id)) : "-")));

            for (var i = 0; i < comp.PendingOffers.Count; i++)
            {
                var offer = comp.PendingOffers[i];
                shell.WriteLine(Loc.GetString("cmd-mrconstructionpool-offer",
                    ("number", i + 1),
                    ("threshold", MathF.Round(offer.Threshold)),
                    ("mix", offer.Mix ? 1 : 0),
                    ("list", string.Join(", ", offer.Rewards.Where(r => progress.IsAvailable(comp, r)).Select(r => r.Id)))));
            }

            shell.WriteLine(Loc.GetString("cmd-mrconstructionpool-closed",
                ("list", comp.Closed.Count > 0 ? string.Join(", ", comp.Closed.Select(c => c.Id)) : "-")));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Testing and balance: every room of the station with its score and upkeep penalties,
/// and the starting station value that is subtracted from the score.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRScoreRoomsCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrscorerooms";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var score))
        {
            found = true;
            shell.WriteLine(Loc.GetString("cmd-mrscorerooms-station",
                ("station", _entMan.ToPrettyString(uid)),
                ("score", (MathF.Round(score.Score) + 0f)),
                ("start", MathF.Round(score.StartScore ?? 0f))));

            if (score.LastResult == null)
                continue;

            foreach (var room in score.LastResult.Rooms)
            {
                shell.WriteLine(Loc.GetString("cmd-mrscorerooms-room",
                    ("x", room.Center.X),
                    ("y", room.Center.Y),
                    ("tiles", room.Tiles),
                    ("score", (MathF.Round(room.Score) + 0f)),
                    ("type", room.RoomType == null ? "-" : Loc.GetString(room.RoomType)),
                    ("source", room.TypeSource.ToString()),
                    ("beacon", room.BeaconProblem == null
                        ? room.BeaconText ?? "-"
                        : $"{room.BeaconText} ({room.BeaconProblem})"),
                    ("trash", MathF.Round(room.TrashPenalty * 100)),
                    ("puddles", MathF.Round(room.PuddlePenalty * 100)),
                    ("dark", MathF.Round(room.DarkPenalty * 100)),
                    ("air", MathF.Round(room.AirBonus * 100))));
            }
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Testing: the hint tasks of the next milestone exactly as the terminal shows them, with every condition.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRHintsCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrhints";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var score))
        {
            found = true;
            if (score.LastResult == null)
                continue;

            var state = score.LastResult;
            var ev = new MRStationScoreUiStateEvent(state);
            _entMan.EventBus.RaiseLocalEvent(uid, ref ev);

            shell.WriteLine(Loc.GetString("cmd-mrhints-header",
                ("station", _entMan.ToPrettyString(uid)),
                ("score", (MathF.Round(state.Score) + 0f)),
                ("milestone", state.NextMilestoneName == null ? "-" : Loc.GetString(state.NextMilestoneName)),
                ("trash", state.TrashCount),
                ("start", state.StartTrash)));

            foreach (var task in state.Hints)
            {
                var room = task.Room == null ? string.Empty : Loc.GetString(task.Room);
                shell.WriteLine(Loc.GetString("cmd-mrhints-task",
                    ("done", task.Advice ? "advice" : task.Done ? "yes" : "no"),
                    ("name", Loc.GetString(task.Name, ("room", room)))));
                foreach (var line in task.Lines)
                {
                    var name = line.Name == null ? string.Empty : Loc.TryGetString(line.Name, out var n) ? n : line.Name;
                    shell.WriteLine(Loc.GetString("cmd-mrhints-line",
                        ("done", line.Done ? "yes" : "no"),
                        ("text", Loc.GetString(line.Text, ("current", line.Current), ("needed", line.Needed), ("name", name)))));
                }
            }
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Balance (DESIGN.md 4.1): the calculated station value without subtracting the starting value.
/// Run it on a fresh round after changing the map, prices or multipliers, and put the value into startScore.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRStationValueCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public override string Command => "mrstationvalue";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var score))
        {
            found = true;
            var config = _proto.Index(score.Config);
            shell.WriteLine(Loc.GetString("cmd-mrstationvalue-line",
                ("station", _entMan.ToPrettyString(uid)),
                ("value", MathF.Round(score.RawScore)),
                ("constant", config.StartScore is { } constant ? MathF.Round(constant).ToString(CultureInfo.InvariantCulture) : "-"),
                ("score", (MathF.Round(score.Score) + 0f))));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Check below zero (DESIGN.md 4.2): how long the score is below zero and when the inspection comes.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRInspectionCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override string Command => "mrinspection";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var found = false;
        var now = _timing.CurTime;
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent, MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var comp, out var score))
        {
            found = true;
            shell.WriteLine(Loc.GetString("cmd-mrinspection-line",
                ("station", _entMan.ToPrettyString(uid)),
                ("score", (MathF.Round(score.Score) + 0f)),
                ("negative", comp.NegativeSince is { } since ? (int) (now - since).TotalMinutes : -1),
                ("due", comp.InspectionDue is { } due ? (int) Math.Ceiling((due - now).TotalMinutes) : -1),
                ("came", comp.InspectionCame ? 1 : 0)));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Inspection decision: fine from the cargo account of every construction station.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRFineCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrfine";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1 || !int.TryParse(args[0], out var amount) || amount <= 0)
        {
            shell.WriteError(Loc.GetString("cmd-mrfine-invalid"));
            return;
        }

        var reason = args.Length > 1 ? string.Join(' ', args[1..]) : Loc.GetString("mr-construction-inspection-default-reason");
        var progress = _entMan.System<MRConstructionProgressSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            found = true;
            progress.Fine(uid, amount, reason);
            shell.WriteLine(Loc.GetString("cmd-mrfine-done", ("station", _entMan.ToPrettyString(uid)), ("money", amount)));
        }

        if (!found)
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
    }
}

/// <summary>
/// MR. Inspection decision: aid with money and things (entity prototypes) at the reward point.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRAidCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;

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

        var progress = _entMan.System<MRConstructionProgressSystem>();
        var found = false;
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            found = true;
            progress.GiveAid(uid, money, spawns);
            shell.WriteLine(Loc.GetString("cmd-mraid-done", ("station", _entMan.ToPrettyString(uid))));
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

/// <summary>
/// MR. Inspection decision: command is dismissed and the round ends.
/// </summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class MRDismissCommandCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entMan = default!;

    public override string Command => "mrdismisscommand";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var reason = args.Length > 0 ? string.Join(' ', args) : Loc.GetString("mr-construction-inspection-default-reason");
        var progress = _entMan.System<MRConstructionProgressSystem>();
        var query = _entMan.EntityQueryEnumerator<MRConstructionProgressComponent>();
        if (!query.MoveNext(out var uid, out _))
        {
            shell.WriteError(Loc.GetString("cmd-mrconstruction-no-station"));
            return;
        }

        progress.DismissCommand(uid, reason);
    }
}
