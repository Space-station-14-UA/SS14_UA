using System.Linq;
using System.Numerics;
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
                ("threshold", MathF.Round(reward.Threshold)),
                ("money", reward.Money),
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
        if (!TryComp<MRConstructionProgressComponent>(station, out var comp) || comp.PendingOptions.Count == 0)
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
        if (ent.Comp.PendingOptions.Count == 0)
            return false;

        var pending = ent.Comp.PendingOptions[0];
        var milestone = _proto.Index(pending.Direction).Milestones[pending.Milestone];
        var picked = milestone.Options.FirstOrDefault(o => o.Id == option);
        if (picked == null)
            return false;

        ent.Comp.PendingOptions.RemoveAt(0);
        GiveReward(ent, picked.Money, picked.Spawns);
        OfferRooms(ent.Comp, picked.Rooms);

        var name = Loc.GetString(picked.Name);
        AddHistory(ent, "mr-station-score-history-option", picked.Name, picked.Color, picked.Icon, who, pending.Threshold);
        AddLog(ent, Loc.GetString("mr-construction-log-option",
            ("threshold", MathF.Round(pending.Threshold)), ("option", name), ("user", who)));
        Announce(ent, Loc.GetString("mr-construction-announce-option", ("option", name)));
        return true;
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

        comp.Chosen.Add(proto.ID);
        comp.Active = proto.ID;
        comp.ActiveReached.Clear();
        comp.PendingChoices.Clear();

        // MR. Development vector: the advance comes right away, together with the room tasks.
        GiveReward(station, proto.AdvanceMoney, proto.AdvanceSpawns);
        OfferRooms(comp, proto.Rooms);

        var name = Loc.GetString(proto.Name);
        AddLog(ent, Loc.GetString("mr-construction-log-direction",
            ("direction", name), ("user", who), ("money", proto.AdvanceMoney)));
        Announce(station, Loc.GetString("mr-construction-announce-direction",
            ("direction", name), ("money", proto.AdvanceMoney)));

        // MR. The score may already be above the first milestones of the branch.
        if (TryComp<MRStationScoreComponent>(station, out var score))
            CheckBranch(ent, score.Score);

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
        OfferRooms(ent.Comp, _proto.Index(ent.Comp.Progression).StartRooms);
    }

    private void OnScoreCalculated(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreCalculatedEvent args)
    {
        TakeSnapshot(ent, args.Score);
        CheckBase(ent, args.Score);
        CheckBranch(ent, args.Score);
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
                ("score", MathF.Round(score.Score)),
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

        var max = MathF.Max(1f, rows.Max(r => r.Score));
        float? previous = null;
        foreach (var row in rows)
        {
            var bar = new string('█', Math.Max(1, (int) MathF.Round(row.Score / max * ChartWidth)));
            var change = previous is { } prev ? MathF.Round(row.Score - prev) : 0f;
            var key = previous == null || change == 0
                ? "mr-construction-summary-row"
                : change > 0 ? "mr-construction-summary-row-up" : "mr-construction-summary-row-down";

            ev.AddLine(Loc.GetString(key,
                ("time", $"{row.Time:hh\\:mm}"),
                ("bar", bar),
                ("score", MathF.Round(row.Score)),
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
            FinishBranch(ent, direction);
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

            // MR. Reward variants: command picks one on the terminal.
            if (milestone.Options.Count > 0)
            {
                ent.Comp.PendingOptions.Add(new MRPendingOptions(active, i, milestone.Threshold));
                Announce(ent, Loc.GetString("mr-construction-announce-options"));
            }

            var choices = milestone.Choices.Where(c => !ent.Comp.Chosen.Contains(c)).ToList();
            if (choices.Count > 0)
            {
                // MR. Fork: wait for the crew to choose how to continue.
                ent.Comp.Active = null;
                OfferChoices(ent, choices, "mr-construction-announce-fork");
                return;
            }

            if (i == direction.Milestones.Count - 1)
            {
                FinishBranch(ent, direction);
                return;
            }
        }
    }

    private void FinishBranch(Entity<MRConstructionProgressComponent> ent, MRConstructionDirectionPrototype direction)
    {
        ent.Comp.Active = null;

        var name = Loc.GetString(direction.Name);
        AddLog(ent, Loc.GetString("mr-construction-log-branch-finished", ("direction", name)));

        if (_proto.Index(ent.Comp.Progression).OfferRemainingDirections)
        {
            Announce(ent, Loc.GetString("mr-construction-announce-branch-finished", ("direction", name)));
            OfferMainDirections(ent);
            return;
        }

        // MR. First version: one branch per round, the ladder ends here.
        AddLog(ent, Loc.GetString("mr-construction-log-all-done"));
        Announce(ent, Loc.GetString("mr-construction-announce-all-done"));
    }

    private void OfferMainDirections(Entity<MRConstructionProgressComponent> ent)
    {
        var progression = _proto.Index(ent.Comp.Progression);
        var remaining = progression.Directions.Where(d => !ent.Comp.Chosen.Contains(d)).ToList();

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

        var rounded = MathF.Round(threshold);

        // MR. The base ladder already announced this threshold; the branch only adds its kit and tasks.
        if (branch)
        {
            AddLog(ent, Loc.GetString("mr-construction-log-branch-milestone",
                ("threshold", rounded), ("count", milestone.Spawns.Count), ("rooms", milestone.Rooms.Count)));
            return;
        }

        AddLog(ent, Loc.GetString("mr-construction-log-milestone", ("threshold", rounded), ("money", milestone.Money)));
        Announce(ent, Loc.GetString("mr-construction-announce-milestone", ("threshold", rounded)));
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
        if (ent.Comp.PendingOptions.Count > 0)
        {
            var pending = ent.Comp.PendingOptions[0];
            state.OptionThreshold = pending.Threshold;
            foreach (var option in _proto.Index(pending.Direction).Milestones[pending.Milestone].Options)
            {
                state.OptionChoices.Add(OptionData(option));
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

        // MR. Next goal: the closest of the next base milestone and the next branch milestone.
        state.NextMilestone = null;
        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            if (ent.Comp.Reached.Contains(i))
                continue;

            state.NextMilestone = progression.Milestones[i].Threshold;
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
                if (state.NextMilestone == null || threshold < state.NextMilestone)
                    state.NextMilestone = threshold;
                break;
            }
        }

        state.DirectionPath = ent.Comp.Chosen.Select(d => _proto.Index(d).Name.Id).ToList();

        state.Tasks.Clear();
        foreach (var (roomTypeId, factor) in ent.Comp.RoomFactors)
        {
            var roomType = _proto.Index(roomTypeId);
            state.Tasks.Add(new MRRoomTaskData
            {
                RoomType = roomType.Name,
                Multiplier = roomType.Multiplier * factor,
                Built = state.Rooms.Any(r => r.RoomType == roomType.Name.Id),
            });
        }

        // MR. Complexes are tasks too: built when some room is part of one.
        foreach (var complexId in ent.Comp.Complexes)
        {
            var complex = _proto.Index(complexId);
            state.Tasks.Add(new MRRoomTaskData
            {
                RoomType = complex.Name,
                Multiplier = 1f + complex.Bonus,
                Built = state.Rooms.Any(r => r.Complex == complex.Name.Id),
            });
        }

        state.Tasks.Sort((a, b) => b.Multiplier.CompareTo(a.Multiplier));

        state.DirectionChoices.Clear();
        foreach (var id in ent.Comp.PendingChoices)
        {
            state.DirectionChoices.Add(DirectionData(_proto.Index(id)));
        }

        FillNextStage(ent, progression, state);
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

        if (state.NextMilestone is not { } next)
            return;

        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            var milestone = progression.Milestones[i];
            if (ent.Comp.Reached.Contains(i) || milestone.Threshold > next)
                continue;

            state.NextMoney += milestone.Money;
            foreach (var offer in milestone.Rooms)
            {
                var roomType = _proto.Index(offer.RoomType);
                state.NextTasks.Add(new MRRoomTaskData
                {
                    RoomType = roomType.Name,
                    Multiplier = roomType.Multiplier * offer.Factor,
                });
            }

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
            foreach (var complexId in milestone.Complexes)
            {
                var complex = _proto.Index(complexId);
                state.NextTasks.Add(new MRRoomTaskData { RoomType = complex.Name, Multiplier = 1f + complex.Bonus });
            }

            foreach (var offer in milestone.Rooms)
            {
                var roomType = _proto.Index(offer.RoomType);
                state.NextTasks.Add(new MRRoomTaskData
                {
                    RoomType = roomType.Name,
                    Multiplier = roomType.Multiplier * offer.Factor,
                });
            }

            foreach (var option in milestone.Options)
            {
                state.NextOptions.Add(OptionData(option));
            }

            foreach (var id in milestone.Choices.Where(c => !ent.Comp.Chosen.Contains(c)))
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
        };
    }

    private static MRDirectionChoiceData OptionData(MRMilestoneOption option)
    {
        return new MRDirectionChoiceData
        {
            Id = option.Id,
            Name = option.Name,
            Description = option.Description,
            Color = option.Color,
            Icon = option.Icon,
            Money = option.Money,
            Crates = option.Spawns.Count,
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
