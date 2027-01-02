using System.Linq;
using System.Numerics;
using Content.Server.Chat.Managers;
using Content.Server.Chat.Systems;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Access.Systems;
using Content.Shared.Cargo;
using Content.Shared.Cargo.Components;
using Content.Shared.GameTicking;
using Content.Shared.Popups;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Round summary: final score, milestones, chosen path, a score chart and the event log.
/// </summary>
public sealed partial class MRConstructionProgressSystem
{
    // MR. Size of the score chart in the round summary.
    private const int ChartRows = 12;

    private const int ChartWidth = 20;

    /// <summary>
    /// MR. Saved score snapshots, oldest first.
    /// </summary>
    public IReadOnlyList<MRScoreSnapshot> GetSnapshots(EntityUid station)
    {
        return TryComp<MRConstructionProgressComponent>(station, out var comp) ? comp.Snapshots : [];
    }

    /// <summary>
    /// MR. Round summary: final score, milestones, chosen path, score over time and the event log.
    /// The round itself is ended by calling the evacuation shuttle from the command console (auto call is off).
    /// </summary>
    private void OnRoundEndText(ref RoundEndTextAppendEvent ev)
    {
        var query = EntityQueryEnumerator<MRConstructionProgressComponent, MRStationScoreComponent>();
        while (query.MoveNext(out var uid, out var comp, out var score))
        {
            var progression = _proto.Index(comp.Progression);
            var path = comp.Chosen.Count > 0
                ? string.Join(" → ", comp.Chosen.Select(d => Loc.GetString(_proto.Index(d).Name)))
                : Loc.GetString("mr-construction-summary-no-direction");

            ev.AddLine(Loc.GetString("mr-construction-summary-header",
                ("station", Name(uid)),
                ("score", MRNumberFormat.Format(score.Score)),
                ("reached", comp.Reached.Count),
                ("total", progression.Milestones.Count),
                ("path", path)));

            // MR. The final score is always the last point of the chart.
            var snapshots = comp.Snapshots.ToList();
            snapshots.Add(new MRScoreSnapshot(_ticker.RoundDuration(), score.Score));
            AppendChart(ref ev, snapshots);

            if (comp.Log.Count > 0)
            {
                ev.AddLine(Loc.GetString("mr-construction-summary-events"));
                foreach (var entry in comp.Log)
                {
                    ev.AddLine($"  [{entry.Time:hh\\:mm}] {entry.Text}");
                }
            }

            ev.AddLine(string.Empty);
        }
    }

    /// <summary>
    /// MR. Score over time as a text bar chart: up to <see cref="ChartRows"/> rows, with the change since the previous row.
    /// </summary>
    private void AppendChart(ref RoundEndTextAppendEvent ev, List<MRScoreSnapshot> snapshots)
    {
        ev.AddLine(Loc.GetString("mr-construction-summary-chart"));

        var rows = new List<MRScoreSnapshot>();
        var step = Math.Max(1, (int) MathF.Ceiling(snapshots.Count / (float) ChartRows));
        for (var i = 0; i < snapshots.Count; i += step)
        {
            rows.Add(snapshots[i]);
        }

        if (rows[^1] != snapshots[^1])
            rows.Add(snapshots[^1]);

        var max = MathF.Max(1f, rows.Max(r => MathF.Abs(r.Score)));
        float? previous = null;
        foreach (var row in rows)
        {
            // MR. Below zero the bar is drawn light.
            var bar = new string(row.Score < 0 ? '░' : '█', Math.Max(1, (int) MathF.Round(MathF.Abs(row.Score) / max * ChartWidth)));
            var change = previous is { } prev ? MathF.Round(row.Score - prev) : 0f;
            var key = previous == null || change == 0
                ? "mr-construction-summary-row"
                : change > 0 ? "mr-construction-summary-row-up" : "mr-construction-summary-row-down";

            ev.AddLine(Loc.GetString(key,
                ("time", $"{row.Time:hh\\:mm}"),
                ("bar", bar),
                ("score", MRNumberFormat.Format(row.Score)),
                ("change", MathF.Abs(change))));
            previous = row.Score;
        }
    }

    private void TakeSnapshot(Entity<MRConstructionProgressComponent> ent, float score)
    {
        var now = _ticker.RoundDuration();
        if (now < ent.Comp.NextSnapshot)
            return;

        ent.Comp.NextSnapshot = now + _proto.Index(ent.Comp.Progression).SnapshotInterval;
        ent.Comp.Snapshots.Add(new MRScoreSnapshot(now, score));
    }
}
