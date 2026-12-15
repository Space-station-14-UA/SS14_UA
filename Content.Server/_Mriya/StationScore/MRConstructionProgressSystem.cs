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

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreCalculatedEvent>(OnScoreCalculated);
        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreUiStateEvent>(OnUiState);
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
            || !comp.PendingChoices.Any(d => d.Id == direction)
            || !_proto.TryIndex<MRConstructionDirectionPrototype>(direction, out var proto))
            return false;

        if (!_access.IsAllowed(user, console))
        {
            _popup.PopupEntity(Loc.GetString("mr-construction-choose-denied"), console, user);
            return false;
        }

        var ent = new Entity<MRConstructionProgressComponent>(station, comp);
        comp.Chosen.Add(proto.ID);
        comp.Active = proto.ID;
        comp.ActiveBase = comp.PendingBase;
        comp.ActiveReached.Clear();
        comp.PendingChoices.Clear();

        // MR. Development vector: the advance comes right away, together with the room tasks.
        GiveReward(station, proto.AdvanceMoney, proto.AdvanceSpawns);
        OfferRooms(comp, proto.Rooms);

        var name = Loc.GetString(proto.Name);
        AddLog(ent, Loc.GetString("mr-construction-log-direction",
            ("direction", name), ("user", user), ("money", proto.AdvanceMoney)));
        Announce(station, Loc.GetString("mr-construction-announce-direction",
            ("direction", name), ("money", proto.AdvanceMoney)));

        // MR. The score may already be above the first milestones of the branch.
        if (TryComp<MRStationScoreComponent>(station, out var score))
            CheckBranch(ent, score.Score);

        return true;
    }

    #endregion

    private void OnScoreCalculated(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreCalculatedEvent args)
    {
        CheckBase(ent, args.Score);
        CheckBranch(ent, args.Score);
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
                OfferMainDirections(ent, milestone.Threshold);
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
            FinishBranch(ent, direction, ent.Comp.ActiveBase);
            return;
        }

        for (var i = 0; i < direction.Milestones.Count; i++)
        {
            if (ent.Comp.ActiveReached.Contains(i))
                continue;

            var milestone = direction.Milestones[i];
            var absolute = ent.Comp.ActiveBase + milestone.Threshold;
            if (score < absolute)
                return; // MR. Branch milestones are reached in order.

            ent.Comp.ActiveReached.Add(i);
            ReachMilestone(ent, milestone, absolute);

            var choices = milestone.Choices.Where(c => !ent.Comp.Chosen.Contains(c)).ToList();
            if (choices.Count > 0)
            {
                // MR. Fork: wait for the crew to choose how to continue.
                ent.Comp.Active = null;
                OfferChoices(ent, choices, absolute, "mr-construction-announce-fork");
                return;
            }

            if (i == direction.Milestones.Count - 1)
            {
                FinishBranch(ent, direction, absolute);
                return;
            }
        }
    }

    private void FinishBranch(Entity<MRConstructionProgressComponent> ent, MRConstructionDirectionPrototype direction, float score)
    {
        ent.Comp.Active = null;

        var name = Loc.GetString(direction.Name);
        AddLog(ent, Loc.GetString("mr-construction-log-branch-finished", ("direction", name)));
        Announce(ent, Loc.GetString("mr-construction-announce-branch-finished", ("direction", name)));

        OfferMainDirections(ent, score);
    }

    private void OfferMainDirections(Entity<MRConstructionProgressComponent> ent, float score)
    {
        var progression = _proto.Index(ent.Comp.Progression);
        var remaining = progression.Directions.Where(d => !ent.Comp.Chosen.Contains(d)).ToList();

        if (remaining.Count == 0)
        {
            AddLog(ent, Loc.GetString("mr-construction-log-all-done"));
            Announce(ent, Loc.GetString("mr-construction-announce-all-done"));
            return;
        }

        OfferChoices(ent, remaining, score, "mr-construction-announce-choose-direction");
    }

    private void OfferChoices(Entity<MRConstructionProgressComponent> ent,
        List<ProtoId<MRConstructionDirectionPrototype>> choices,
        float score,
        string announcement)
    {
        ent.Comp.PendingChoices = choices;
        ent.Comp.PendingBase = score;
        Announce(ent, Loc.GetString(announcement));
    }

    private void ReachMilestone(Entity<MRConstructionProgressComponent> ent, MRConstructionMilestone milestone, float threshold)
    {
        GiveReward(ent, milestone.Money, milestone.Spawns);
        OfferRooms(ent.Comp, milestone.Rooms);

        var rounded = MathF.Round(threshold);
        AddLog(ent, Loc.GetString("mr-construction-log-milestone", ("threshold", rounded), ("money", milestone.Money)));
        Announce(ent, milestone.Money != 0
            ? Loc.GetString("mr-construction-announce-milestone-money", ("threshold", rounded), ("money", milestone.Money))
            : Loc.GetString("mr-construction-announce-milestone", ("threshold", rounded)));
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

                var absolute = ent.Comp.ActiveBase + direction.Milestones[i].Threshold;
                if (state.NextMilestone == null || absolute < state.NextMilestone)
                    state.NextMilestone = absolute;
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

        state.Tasks.Sort((a, b) => b.Multiplier.CompareTo(a.Multiplier));

        state.DirectionChoices.Clear();
        foreach (var id in ent.Comp.PendingChoices)
        {
            var proto = _proto.Index(id);
            state.DirectionChoices.Add(new MRDirectionChoiceData
            {
                Id = proto.ID,
                Name = proto.Name,
                Description = proto.Description,
            });
        }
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

    private void AddLog(Entity<MRConstructionProgressComponent> ent, string text)
    {
        ent.Comp.Log.Add(new MRConstructionLogEntry(_ticker.RoundDuration(), text));
        Log.Info($"{ToPrettyString(ent)}: {text}");
    }
}
