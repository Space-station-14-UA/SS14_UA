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
/// MR. Milestones and the direction tree of the "Great Construction" mode.
/// Base milestones lead to the choice of a main direction. Each direction gives an advance,
/// offers room tasks (bonus multipliers) and has its own milestones, which may fork into
/// sub-directions. When a branch is finished, the main directions not chosen yet are offered.
/// Every reward is given once and never taken back.
/// </summary>
public sealed partial class MRConstructionProgressSystem : EntitySystem
{
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private SharedCargoSystem _cargo = default!;
    [Dependency] private ServerStationSystem _station = default!;
    [Dependency] private AccessReaderSystem _access = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IChatManager _chatManager = default!;

    private static readonly Color AnnouncementColor = Color.Gold;

    // MR. Size of the score chart in the round summary.
    private const int ChartRows = 12;
    private const int ChartWidth = 20;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MRConstructionProgressComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreCalculatedEvent>(OnScoreCalculated);
        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreUiStateEvent>(OnUiState);
        SubscribeLocalEvent<RoundEndTextAppendEvent>(OnRoundEndText);
    }

    #region Public API

    /// <summary>
    /// MR. Direction bonus for a room type: 1 until some chosen direction offered this room as a task.
    /// </summary>
    public float GetRoomFactor(EntityUid station, ProtoId<MRRoomTypePrototype> roomType)
    {
        if (!TryComp<MRConstructionProgressComponent>(station, out var comp))
            return 1f;

        return comp.RoomFactors.GetValueOrDefault(roomType, 1f);
    }

    /// <summary>
    /// MR. First chosen (main) direction of the station, if any.
    /// </summary>
    public ProtoId<MRConstructionDirectionPrototype>? GetDirection(EntityUid station)
    {
        if (TryComp<MRConstructionProgressComponent>(station, out var comp) && comp.Chosen.Count > 0)
            return comp.Chosen[0];

        return null;
    }

    /// <summary>
    /// MR. Room complexes that count for the station now.
    /// </summary>
    public IReadOnlyCollection<ProtoId<MRRoomComplexPrototype>> GetComplexes(EntityUid station)
    {
        return TryComp<MRConstructionProgressComponent>(station, out var comp) ? comp.Complexes : [];
    }

    /// <summary>
    /// MR. The score milestones are measured against. The one place where the start value
    /// of the station will be subtracted later (DESIGN.md 4.1, not done yet).
    /// </summary>
    public float GetLadderScore(EntityUid station, float score)
    {
        return score;
    }

    public bool IsTaken(MRConstructionProgressComponent comp, ProtoId<MRConstructionRewardPrototype> id)
    {
        return comp.Taken.Contains(id);
    }

    /// <summary>
    /// MR. Reward can be given now: not taken yet and everything it requires is taken.
    /// </summary>
    public bool IsAvailable(MRConstructionProgressComponent comp, ProtoId<MRConstructionRewardPrototype> id)
    {
        if (comp.Taken.Contains(id) || !_proto.TryIndex(id, out var reward))
            return false;

        return reward.Requires.All(comp.Taken.Contains);
    }

    /// <summary>
    /// MR. All rewards listed on the milestones of a branch, in order, without repeats.
    /// This is the pool that mixing takes from.
    /// </summary>
    public List<ProtoId<MRConstructionRewardPrototype>> GetBranchPool(ProtoId<MRConstructionDirectionPrototype> branch)
    {
        var pool = new List<ProtoId<MRConstructionRewardPrototype>>();
        foreach (var milestone in _proto.Index(branch).Milestones)
        {
            foreach (var id in milestone.Offer)
            {
                if (!pool.Contains(id))
                    pool.Add(id);
            }
        }

        return pool;
    }

    /// <summary>
    /// MR. The branch whose pool is used now: the active one, or the last finished one.
    /// </summary>
    public ProtoId<MRConstructionDirectionPrototype>? GetPoolBranch(MRConstructionProgressComponent comp)
    {
        return comp.Active ?? comp.FinishedBranch;
    }

    /// <summary>
    /// MR. Rewards of the first waiting offer that can still be picked.
    /// </summary>
    public List<MRConstructionRewardPrototype> GetOfferedRewards(MRConstructionProgressComponent comp)
    {
        if (comp.PendingOffers.Count == 0)
            return [];

        return comp.PendingOffers[0].Rewards
            .Where(id => IsAvailable(comp, id))
            .Select(id => _proto.Index(id))
            .ToList();
    }

    public IReadOnlyList<MRConstructionLogEntry> GetLog(EntityUid station)
    {
        return TryComp<MRConstructionProgressComponent>(station, out var comp) ? comp.Log : [];
    }

    /// <summary>
    /// MR. Called from the construction terminal. Only people with the terminal's access may choose.
    /// </summary>
    public bool TryChooseDirection(EntityUid station, EntityUid user, EntityUid console, string direction)
    {
        if (!TryComp<MRConstructionProgressComponent>(station, out var comp)
            || !comp.PendingChoices.Any(d => d.Id == direction))
            return false;

        if (!_access.IsAllowed(user, console))
        {
            _popup.PopupEntity(Loc.GetString("mr-construction-choose-denied"), console, user);
            return false;
        }

        return ChooseDirection((station, comp), direction, Name(user));
    }

    /// <summary>
    /// MR. Terminal button: gives all rewards of reached milestones that were not taken yet.
    /// Only people with the terminal's access (command) may take them.
    /// </summary>
    public bool TryClaimRewards(EntityUid station, EntityUid user, EntityUid console)
    {
        if (!TryComp<MRConstructionProgressComponent>(station, out var comp) || comp.PendingRewards.Count == 0)
            return false;

        if (!_access.IsAllowed(user, console))
        {
            _popup.PopupEntity(Loc.GetString("mr-construction-choose-denied"), console, user);
            return false;
        }

        ClaimRewards((station, comp), Name(user));
        _popup.PopupEntity(Loc.GetString("mr-construction-reward-claimed"), console, user);
        return true;
    }

    /// <summary>
    /// MR. Gives all waiting rewards without an access check (terminal or tests).
    /// </summary>
    public void ClaimRewards(Entity<MRConstructionProgressComponent> ent, string who)
    {
        foreach (var reward in ent.Comp.PendingRewards)
        {
            GiveReward(ent, reward.Money, reward.Spawns);
            AddLog(ent, Loc.GetString("mr-construction-log-reward-claimed",
                ("threshold", FormatNumber(reward.Threshold)),
                ("money", reward.Money), ("moneyText", FormatNumber(reward.Money)),
                ("count", reward.Spawns.Count),
                ("user", who)));
        }

        ent.Comp.PendingRewards.Clear();
    }

    /// <summary>
    /// MR. Terminal button: command picks a reward variant of the oldest direction milestone waiting for it.
    /// </summary>
    public bool TryPickOption(EntityUid station, EntityUid user, EntityUid console, string option)
    {
        if (!TryComp<MRConstructionProgressComponent>(station, out var comp) || comp.PendingOffers.Count == 0)
            return false;

        if (!_access.IsAllowed(user, console))
        {
            _popup.PopupEntity(Loc.GetString("mr-construction-choose-denied"), console, user);
            return false;
        }

        return PickOption((station, comp), option, Name(user));
    }

    /// <summary>
    /// MR. Picks a reward variant without an access check (terminal or admin command). The reward comes right away.
    /// </summary>
    public bool PickOption(Entity<MRConstructionProgressComponent> ent, string option, string who)
    {
        if (ent.Comp.PendingOffers.Count == 0)
            return false;

        var pending = ent.Comp.PendingOffers[0];
        var picked = GetOfferedRewards(ent.Comp).FirstOrDefault(r => r.ID == option);
        if (picked == null)
            return false;

        // MR. Exactly one per offer; the others stay untaken and come back where they are listed again.
        ent.Comp.PendingOffers.RemoveAt(0);
        TakeReward(ent, picked, who, pending.Threshold);
        PruneOffers(ent);
        return true;
    }

    /// <summary>
    /// MR. Gives a reward: money, crates, room tasks; marks it taken so it never comes again.
    /// </summary>
    private void TakeReward(Entity<MRConstructionProgressComponent> ent,
        MRConstructionRewardPrototype reward,
        string who,
        float threshold)
    {
        ent.Comp.Taken.Add(reward.ID);
        ent.Comp.TakenOrder.Add(reward.ID);
        RecordBaselines(ent, reward.Tasks, $"reward:{reward.ID}");
        GiveReward(ent, reward.Money, reward.Spawns);
        OfferRooms(ent.Comp, reward.Rooms);

        var name = Loc.GetString(reward.Name);
        AddHistory(ent, "mr-station-score-history-option", reward.Name, reward.Color, reward.Icon, who, threshold);
        AddLog(ent, Loc.GetString("mr-construction-log-option",
            ("threshold", FormatNumber(threshold)), ("option", name), ("user", who), ("money", reward.Money), ("moneyText", FormatNumber(reward.Money))));
        Announce(ent, Loc.GetString("mr-construction-announce-option", ("option", name), ("money", reward.Money), ("moneyText", FormatNumber(reward.Money))));
    }

    /// <summary>
    /// MR. Drops waiting offers that have nothing left to pick (all taken somewhere else).
    /// </summary>
    private void PruneOffers(Entity<MRConstructionProgressComponent> ent)
    {
        ent.Comp.PendingOffers.RemoveAll(o => !o.Rewards.Any(id => IsAvailable(ent.Comp, id)));
    }

    /// <summary>
    /// MR. Queues the rewards of a milestone for command to pick one. Nothing is queued if all were taken.
    /// </summary>
    private void AddOffer(Entity<MRConstructionProgressComponent> ent,
        float threshold,
        List<ProtoId<MRConstructionRewardPrototype>> rewards,
        bool mix,
        LocId? name = null)
    {
        if (rewards.Count == 0)
            return;

        if (!rewards.Any(id => IsAvailable(ent.Comp, id)))
        {
            AddLog(ent, Loc.GetString("mr-construction-log-offer-empty", ("threshold", FormatNumber(threshold))));
            return;
        }

        ent.Comp.PendingOffers.Add(new MRPendingOffer(threshold, rewards.ToList(), mix, name));

        // MR. Station announcement and a chat line: a reward can be chosen now.
        var milestone = mix
            ? Loc.GetString("mr-construction-milestone-mix", ("threshold", FormatNumber(threshold)))
            : MilestoneName(name, threshold);
        Announce(ent, Loc.GetString(mix ? "mr-construction-announce-mix" : "mr-construction-announce-options",
            ("milestone", milestone)));
        _chatManager.DispatchServerAnnouncement(Loc.GetString("mr-construction-chat-choice", ("milestone", milestone)),
            AnnouncementColor);
    }

    /// <summary>
    /// MR. Chooses one of the offered directions without an access check (terminal or admin command).
    /// </summary>
    public bool ChooseDirection(Entity<MRConstructionProgressComponent> ent, string direction, string who)
    {
        var comp = ent.Comp;
        var station = ent.Owner;
        if (!comp.PendingChoices.Any(d => d.Id == direction)
            || !_proto.TryIndex<MRConstructionDirectionPrototype>(direction, out var proto))
            return false;

        var kind = comp.Chosen.Count == 0 ? "mr-station-score-history-direction" : "mr-station-score-history-subdirection";
        var threshold = TryComp<MRStationScoreComponent>(station, out var current) ? current.Score : 0f;
        AddHistory(ent, kind, proto.Name, proto.Color, proto.Icon, who, threshold);

        // MR. Final fork: the paths not chosen are closed for the whole round.
        if (comp.PendingExclusive)
        {
            foreach (var other in comp.PendingChoices)
            {
                if (other != proto.ID)
                    comp.Closed.Add(other);
            }
        }

        comp.Chosen.Add(proto.ID);
        RecordBaselines(ent, proto.Tasks, $"direction:{proto.ID}");
        comp.Active = proto.ID;
        comp.ActiveReached.Clear();
        comp.PendingChoices.Clear();
        comp.PendingExclusive = false;

        // MR. Development vector: the advance comes right away, together with the room tasks.
        GiveReward(station, proto.AdvanceMoney, proto.AdvanceSpawns);
        OfferRooms(comp, proto.Rooms);

        var name = Loc.GetString(proto.Name);
        AddLog(ent, Loc.GetString("mr-construction-log-direction",
            ("direction", name), ("user", who), ("money", proto.AdvanceMoney), ("moneyText", FormatNumber(proto.AdvanceMoney))));
        Announce(station, Loc.GetString("mr-construction-announce-direction",
            ("direction", name), ("money", proto.AdvanceMoney), ("moneyText", FormatNumber(proto.AdvanceMoney))));

        // MR. The score may already be above the first milestones of the branch.
        if (TryComp<MRStationScoreComponent>(station, out var score))
            CheckBranch(ent, GetLadderScore(station, score.Score));

        return true;
    }

    #endregion

    /// <summary>
    /// MR. Saved score snapshots, oldest first.
    /// </summary>
    public IReadOnlyList<MRScoreSnapshot> GetSnapshots(EntityUid station)
    {
        return TryComp<MRConstructionProgressComponent>(station, out var comp) ? comp.Snapshots : [];
    }

    private void OnStartup(Entity<MRConstructionProgressComponent> ent, ref ComponentStartup args)
    {
        var progression = _proto.Index(ent.Comp.Progression);
        OfferRooms(ent.Comp, progression.StartRooms);

        if (progression.IntroAnnouncement != null)
            ent.Comp.IntroAt = _timing.CurTime + progression.IntroDelay;
        if (progression.ReminderAnnouncement != null)
            ent.Comp.ReminderAt = _timing.CurTime + progression.ReminderDelay;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // MR. Help at round start (DESIGN.md 5.3).
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<MRConstructionProgressComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.IntroAt is { } intro && now >= intro)
            {
                comp.IntroAt = null;
                if (_proto.Index(comp.Progression).IntroAnnouncement is { } text)
                    Announce(uid, Loc.GetString(text));
            }

            if (comp.ReminderAt is { } reminder && now >= reminder)
            {
                comp.ReminderAt = null;
                if (comp.Reached.Count == 0 && _proto.Index(comp.Progression).ReminderAnnouncement is { } text)
                    Announce(uid, Loc.GetString(text));
            }

            UpdateInspection((uid, comp), now);
        }
    }

    /// <summary>
    /// MR. Name of a milestone for texts: its own name or "milestone N points".
    /// </summary>
    public string MilestoneName(LocId? name, float threshold)
    {
        return name is { } id
            ? Loc.GetString(id)
            : Loc.GetString("mr-construction-milestone-default", ("threshold", FormatNumber(threshold)));
    }

    /// <summary>
    /// MR. Numbers with a space between thousands: 10 000.
    /// </summary>
    public static string FormatNumber(float value)
    {
        return MRNumberFormat.Format(value);
    }

    private void OnScoreCalculated(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreCalculatedEvent args)
    {
        TakeSnapshot(ent, args.Score);

        // MR. Every threshold is compared with one value (see GetLadderScore).
        var score = GetLadderScore(ent, args.Score);
        CheckBase(ent, score);
        CheckBranch(ent, score);
        CheckMix(ent, score);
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
                ("score", FormatNumber(score.Score)),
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
                ("score", FormatNumber(row.Score)),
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

    private void CheckBase(Entity<MRConstructionProgressComponent> ent, float score)
    {
        var progression = _proto.Index(ent.Comp.Progression);

        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            var milestone = progression.Milestones[i];
            if (ent.Comp.Reached.Contains(i) || score < milestone.Threshold)
                continue;

            // MR. Mark first: the reward is given exactly once.
            ent.Comp.Reached.Add(i);
            ReachMilestone(ent, milestone, milestone.Threshold);
            AddOffer(ent, milestone.Threshold, milestone.Offer, mix: false, milestone.Name);

            if (milestone.ChooseDirection
                && ent.Comp.Chosen.Count == 0
                && ent.Comp.PendingChoices.Count == 0)
            {
                OfferMainDirections(ent);
            }
        }
    }

    private void CheckBranch(Entity<MRConstructionProgressComponent> ent, float score)
    {
        if (ent.Comp.Active is not { } active || ent.Comp.PendingChoices.Count > 0)
            return;

        var direction = _proto.Index(active);
        if (direction.Milestones.Count == 0)
        {
            FinishBranch(ent, direction, score);
            return;
        }

        for (var i = 0; i < direction.Milestones.Count; i++)
        {
            if (ent.Comp.ActiveReached.Contains(i))
                continue;

            var milestone = direction.Milestones[i];
            if (score < milestone.Threshold)
                return; // MR. Branch milestones are reached in order.

            ent.Comp.ActiveReached.Add(i);
            ReachMilestone(ent, milestone, milestone.Threshold, branch: true);

            // MR. Rewards: command picks exactly one on the terminal.
            AddOffer(ent, milestone.Threshold, milestone.Offer, mix: false, milestone.Name);

            var choices = milestone.Choices
                .Where(c => !ent.Comp.Chosen.Contains(c) && !ent.Comp.Closed.Contains(c))
                .ToList();
            if (choices.Count > 0)
            {
                // MR. Fork: wait for the crew to choose how to continue.
                ent.Comp.Active = null;
                OfferChoices(ent, choices, "mr-construction-announce-fork");
                ent.Comp.PendingExclusive = milestone.ExclusiveChoice;
                return;
            }

            if (i == direction.Milestones.Count - 1)
            {
                FinishBranch(ent, direction, milestone.Threshold);
                return;
            }
        }
    }

    private void FinishBranch(Entity<MRConstructionProgressComponent> ent,
        MRConstructionDirectionPrototype direction,
        float threshold)
    {
        ent.Comp.Active = null;

        // MR. Mixing starts counting from the last milestone of this branch.
        ent.Comp.FinishedBranch = direction.ID;
        ent.Comp.FinishedAt = threshold;
        ent.Comp.MixReached = 0;
        ent.Comp.MixDone = false;

        var name = Loc.GetString(direction.Name);
        AddLog(ent, Loc.GetString("mr-construction-log-branch-finished", ("direction", name)));

        var progression = _proto.Index(ent.Comp.Progression);
        if (progression.OfferRemainingDirections)
        {
            Announce(ent, Loc.GetString("mr-construction-announce-branch-finished", ("direction", name)));
            OfferMainDirections(ent);
            return;
        }

        // MR. Version 2: the branch goes on with mixing of untaken rewards.
        if (progression.MixStep > 0)
        {
            Announce(ent, Loc.GetString("mr-construction-announce-mix-start",
                ("direction", name), ("step", FormatNumber(progression.MixStep))));
            return;
        }

        // MR. First version: one branch per round, the ladder ends here.
        AddLog(ent, Loc.GetString("mr-construction-log-all-done"));
        Announce(ent, Loc.GetString("mr-construction-announce-all-done"));
    }

    /// <summary>
    /// MR. After the last milestone of the branch: every MixStep points one more reward from the
    /// branch pool (not taken yet). Each step fires once; the pool running dry stops it.
    /// </summary>
    private void CheckMix(Entity<MRConstructionProgressComponent> ent, float score)
    {
        var progression = _proto.Index(ent.Comp.Progression);
        if (ent.Comp.Active != null
            || ent.Comp.FinishedBranch is not { } branch
            || ent.Comp.MixDone
            || progression.MixStep <= 0)
            return;

        while (score >= ent.Comp.FinishedAt + progression.MixStep * (ent.Comp.MixReached + 1))
        {
            ent.Comp.MixReached++;
            var threshold = ent.Comp.FinishedAt + progression.MixStep * ent.Comp.MixReached;

            // MR. Rewards already waiting in another offer are not mixed in again.
            var waiting = ent.Comp.PendingOffers.SelectMany(o => o.Rewards).ToHashSet();
            var pool = GetBranchPool(branch)
                .Where(id => IsAvailable(ent.Comp, id) && !waiting.Contains(id))
                .ToList();

            if (pool.Count == 0)
            {
                ent.Comp.MixDone = true;
                AddLog(ent, Loc.GetString("mr-construction-log-mix-empty"));
                Announce(ent, Loc.GetString("mr-construction-announce-mix-empty"));
                return;
            }

            _random.Shuffle(pool);
            if (progression.MixMode == MRMixMode.Direct)
            {
                TakeReward(ent, _proto.Index(pool[0]), Loc.GetString("mr-construction-mix-who"), threshold);
                PruneOffers(ent);
                continue;
            }

            AddOffer(ent, threshold, pool.Take(Math.Max(1, progression.MixChoices)).ToList(), mix: true);
        }
    }

    private void OfferMainDirections(Entity<MRConstructionProgressComponent> ent)
    {
        var progression = _proto.Index(ent.Comp.Progression);
        var remaining = progression.Directions
            .Where(d => !ent.Comp.Chosen.Contains(d) && !ent.Comp.Closed.Contains(d))
            .ToList();

        if (remaining.Count == 0)
        {
            AddLog(ent, Loc.GetString("mr-construction-log-all-done"));
            Announce(ent, Loc.GetString("mr-construction-announce-all-done"));
            return;
        }

        OfferChoices(ent, remaining, "mr-construction-announce-choose-direction");
    }

    private void OfferChoices(Entity<MRConstructionProgressComponent> ent,
        List<ProtoId<MRConstructionDirectionPrototype>> choices,
        string announcement)
    {
        ent.Comp.PendingChoices = choices;
        ent.Comp.PendingExclusive = false;
        Announce(ent, Loc.GetString(announcement));
    }

    private void ReachMilestone(Entity<MRConstructionProgressComponent> ent,
        MRConstructionMilestone milestone,
        float threshold,
        bool branch = false)
    {
        // MR. The reward waits on the terminal until command takes it; room tasks start at once.
        if (milestone.Money != 0 || milestone.Spawns.Count > 0)
            ent.Comp.PendingRewards.Add(new MRPendingReward(threshold, milestone.Money, milestone.Spawns.ToList()));

        OfferRooms(ent.Comp, milestone.Rooms);
        ent.Comp.Complexes.UnionWith(milestone.Complexes);

        var rounded = FormatNumber(threshold);

        // MR. The base ladder already announced this threshold; the branch only adds its kit and tasks.
        if (branch)
        {
            AddLog(ent, Loc.GetString("mr-construction-log-branch-milestone",
                ("threshold", rounded), ("count", milestone.Spawns.Count), ("rooms", milestone.Rooms.Count)));
            return;
        }

        AddLog(ent, Loc.GetString("mr-construction-log-milestone", ("threshold", rounded), ("money", milestone.Money), ("moneyText", FormatNumber(milestone.Money))));

        // MR. A milestone with rewards to pick announces the pick instead (AddOffer).
        if ((milestone.Money != 0 || milestone.Spawns.Count > 0) && milestone.Offer.Count == 0)
            Announce(ent, Loc.GetString("mr-construction-announce-milestone",
                ("milestone", MilestoneName(milestone.Name, threshold))));
    }

    private void GiveReward(EntityUid station, int money, List<EntProtoId> spawns)
    {
        if (money != 0 && TryComp<StationBankAccountComponent>(station, out var bank))
            _cargo.UpdateBankAccount((station, bank), money, bank.PrimaryAccount);

        if (spawns.Count == 0)
            return;

        var coords = GetRewardCoordinates(station);
        foreach (var proto in spawns)
        {
            Spawn(proto, coords);
        }
    }

    private static void OfferRooms(MRConstructionProgressComponent comp, List<MRRoomOffer> rooms)
    {
        foreach (var offer in rooms)
        {
            // MR. If several directions offer the same room, the highest priority wins.
            comp.RoomFactors[offer.RoomType] =
                MathF.Max(comp.RoomFactors.GetValueOrDefault(offer.RoomType, 0f), offer.Factor);
        }
    }

    /// <summary>
    /// MR. Next goal: the closest of the next base milestone and the next branch milestone;
    /// after the branch, the next mix step. Null when nothing is left.
    /// </summary>
    public float? GetNextMilestone(Entity<MRConstructionProgressComponent> ent)
    {
        var progression = _proto.Index(ent.Comp.Progression);
        float? next = null;
        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            if (ent.Comp.Reached.Contains(i))
                continue;

            next = progression.Milestones[i].Threshold;
            break;
        }

        if (ent.Comp.Active is { } active)
        {
            var direction = _proto.Index(active);
            for (var i = 0; i < direction.Milestones.Count; i++)
            {
                if (ent.Comp.ActiveReached.Contains(i))
                    continue;

                var threshold = direction.Milestones[i].Threshold;
                if (next == null || threshold < next)
                    next = threshold;
                break;
            }
        }

        // MR. After the branch: the next mix step is the goal.
        if (next == null
            && ent.Comp.Active == null
            && ent.Comp.FinishedBranch != null
            && !ent.Comp.MixDone
            && progression.MixStep > 0)
        {
            next = ent.Comp.FinishedAt + progression.MixStep * (ent.Comp.MixReached + 1);
        }

        return next;
    }

    private void OnUiState(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreUiStateEvent args)
    {
        var state = args.State;
        var progression = _proto.Index(ent.Comp.Progression);

        state.TotalMilestones = progression.Milestones.Count;
        state.ReachedMilestones = ent.Comp.Reached.Count;
        state.PreviousMilestone = ent.Comp.Reached.Count > 0
            ? ent.Comp.Reached.Max(i => progression.Milestones[i].Threshold)
            : 0f;

        state.RewardCount = ent.Comp.PendingRewards.Count;
        state.RewardMoney = ent.Comp.PendingRewards.Sum(r => r.Money);
        state.RewardCrates = ent.Comp.PendingRewards.Sum(r => r.Spawns.Count);

        state.OptionChoices.Clear();
        state.OptionThreshold = 0f;
        state.OptionIsMix = false;
        if (ent.Comp.PendingOffers.Count > 0)
        {
            var pending = ent.Comp.PendingOffers[0];
            state.OptionThreshold = pending.Threshold;
            state.OptionIsMix = pending.Mix;
            state.OptionMilestoneName = pending.Name?.Id;
            foreach (var reward in GetOfferedRewards(ent.Comp))
            {
                state.OptionChoices.Add(OptionData(reward));
            }
        }

        state.History.Clear();
        foreach (var record in ent.Comp.History)
        {
            state.History.Add(new MRHistoryEntryData
            {
                Time = record.Time,
                Kind = record.Kind,
                Name = record.Name,
                Color = record.Color,
                Icon = record.Icon,
                Who = record.Who,
                Threshold = record.Threshold,
            });
        }

        state.NextMilestone = GetNextMilestone(ent);

        state.DirectionPath = ent.Comp.Chosen.Select(d => _proto.Index(d).Name.Id).ToList();

        // MR. Version 1 room tasks (room types with multipliers) are not shown any more:
        // hint tasks of the next milestone replace them (DESIGN.md 5.3).
        state.Tasks.Clear();

        state.DirectionChoices.Clear();
        foreach (var id in ent.Comp.PendingChoices)
        {
            state.DirectionChoices.Add(DirectionData(_proto.Index(id)));
        }

        FillNextStage(ent, progression, state);
        FillHints(ent, progression, state);
    }

    /// <summary>
    /// MR. What the next milestone brings: base money, the direction choice, and on the active branch
    /// its room tasks, reward variants and fork.
    /// </summary>
    private void FillNextStage(Entity<MRConstructionProgressComponent> ent,
        MRConstructionProgressionPrototype progression,
        MRStationScoreBoundUserInterfaceState state)
    {
        state.NextMoney = 0;
        state.NextTasks.Clear();
        state.NextOptions.Clear();
        state.NextDirections.Clear();
        state.NextMilestoneName = null;

        if (state.NextMilestone is not { } next)
            return;

        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            var milestone = progression.Milestones[i];
            if (ent.Comp.Reached.Contains(i) || milestone.Threshold > next)
                continue;

            state.NextMoney += milestone.Money;
            state.NextMilestoneName ??= milestone.Name?.Id;
            AddNextOffers(ent.Comp, milestone, state);

            if (milestone.ChooseDirection && ent.Comp.Chosen.Count == 0)
            {
                foreach (var id in progression.Directions)
                {
                    state.NextDirections.Add(DirectionData(_proto.Index(id)));
                }
            }
        }

        if (ent.Comp.Active is not { } active)
            return;

        var direction = _proto.Index(active);
        for (var i = 0; i < direction.Milestones.Count; i++)
        {
            if (ent.Comp.ActiveReached.Contains(i))
                continue;

            var milestone = direction.Milestones[i];
            if (milestone.Threshold > next)
                break;

            state.NextMoney += milestone.Money;
            state.NextMilestoneName ??= milestone.Name?.Id;
            AddNextOffers(ent.Comp, milestone, state);

            foreach (var id in milestone.Choices.Where(c => !ent.Comp.Chosen.Contains(c) && !ent.Comp.Closed.Contains(c)))
            {
                state.NextDirections.Add(DirectionData(_proto.Index(id)));
            }

            break; // MR. Branch milestones come in order: only the closest one.
        }
    }

    private static MRDirectionChoiceData DirectionData(MRConstructionDirectionPrototype proto)
    {
        return new MRDirectionChoiceData
        {
            Id = proto.ID,
            Name = proto.Name,
            Description = proto.Description,
            Color = proto.Color,
            Icon = proto.Icon,
            Money = proto.AdvanceMoney,
            Crates = proto.AdvanceSpawns.Count,
            Spawns = proto.AdvanceSpawns.Select(s => s.Id).ToList(),
        };
    }

    /// <summary>
    /// MR. Preview: rewards of the milestone that could be picked now.
    /// </summary>
    private void AddNextOffers(MRConstructionProgressComponent comp,
        MRConstructionMilestone milestone,
        MRStationScoreBoundUserInterfaceState state)
    {
        foreach (var id in milestone.Offer)
        {
            if (IsAvailable(comp, id))
                state.NextOptions.Add(OptionData(_proto.Index(id)));
        }
    }

    private static MRDirectionChoiceData OptionData(MRConstructionRewardPrototype option)
    {
        return new MRDirectionChoiceData
        {
            Id = option.ID,
            Name = option.Name,
            Description = option.Description,
            Color = option.Color,
            Icon = option.Icon,
            Money = option.Money,
            Crates = option.Spawns.Count,
            Spawns = option.Spawns.Select(s => s.Id).ToList(),
        };
    }

    private EntityCoordinates GetRewardCoordinates(EntityUid station)
    {
        var spawns = EntityQueryEnumerator<MRConstructionRewardSpawnComponent, TransformComponent>();
        while (spawns.MoveNext(out var uid, out _, out var xform))
        {
            if (_station.GetOwningStation(uid, xform) == station)
                return xform.Coordinates;
        }

        // MR. No reward point on the map: use a construction terminal, then the station center.
        var consoles = EntityQueryEnumerator<MRStationScoreConsoleComponent, TransformComponent>();
        while (consoles.MoveNext(out var uid, out _, out var xform))
        {
            if (_station.GetOwningStation(uid, xform) == station)
                return xform.Coordinates;
        }

        if (_station.GetLargestGrid(station) is { } grid)
            return new EntityCoordinates(grid, Vector2.Zero);

        return EntityCoordinates.Invalid;
    }

    private void Announce(EntityUid station, string message)
    {
        Log.Info($"{ToPrettyString(station)}: announcement: {message}");
        _chat.DispatchStationAnnouncement(station,
            message,
            Loc.GetString("mr-construction-announcer"),
            colorOverride: AnnouncementColor);
    }

    private void AddHistory(Entity<MRConstructionProgressComponent> ent,
        string kind,
        string name,
        Color color,
        SpriteSpecifier? icon,
        string who,
        float threshold)
    {
        ent.Comp.History.Add(new MRChoiceRecord(_ticker.RoundDuration(), kind, name, color, icon, who, threshold));
    }

    private void AddLog(Entity<MRConstructionProgressComponent> ent, string text)
    {
        ent.Comp.Log.Add(new MRConstructionLogEntry(_ticker.RoundDuration(), text));
        Log.Info($"{ToPrettyString(ent)}: {text}");
    }
}
