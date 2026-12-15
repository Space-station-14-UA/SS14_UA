using System.Linq;
using System.Numerics;
using Content.Server.Chat.Systems;
using Content.Shared.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Access.Systems;
using Content.Shared.Cargo;
using Content.Shared.Cargo.Components;
using Content.Shared.Popups;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Milestones of the "Great Construction" mode. When the station score reaches a threshold,
/// the reward is given once and never taken back. One milestone asks the crew to choose a direction.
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
    [Dependency] private SharedTransformSystem _transform = default!;

    private static readonly Color AnnouncementColor = Color.Gold;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreCalculatedEvent>(OnScoreCalculated);
        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreUiStateEvent>(OnUiState);
    }

    private void OnScoreCalculated(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreCalculatedEvent args)
    {
        var progression = _proto.Index(ent.Comp.Progression);

        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            var milestone = progression.Milestones[i];
            if (ent.Comp.Reached.Contains(i) || args.Score < milestone.Threshold)
                continue;

            ReachMilestone(ent, i, milestone);
        }
    }

    private void ReachMilestone(Entity<MRConstructionProgressComponent> ent, int index, MRConstructionMilestone milestone)
    {
        // MR. Mark first: the reward is given exactly once.
        ent.Comp.Reached.Add(index);

        if (milestone.Money != 0 && TryComp<StationBankAccountComponent>(ent, out var bank))
            _cargo.UpdateBankAccount((ent, bank), milestone.Money, bank.PrimaryAccount);

        if (milestone.Spawns.Count > 0)
        {
            var coords = GetRewardCoordinates(ent);
            foreach (var proto in milestone.Spawns)
            {
                Spawn(proto, coords);
            }
        }

        var threshold = MathF.Round(milestone.Threshold);
        AddLog(ent, Loc.GetString("mr-construction-log-milestone", ("threshold", threshold), ("money", milestone.Money)));

        var message = milestone.Money != 0
            ? Loc.GetString("mr-construction-announce-milestone-money", ("threshold", threshold), ("money", milestone.Money))
            : Loc.GetString("mr-construction-announce-milestone", ("threshold", threshold));

        if (milestone.ChooseDirection && ent.Comp.Direction == null)
        {
            ent.Comp.ChoicePending = true;
            message += "\n" + Loc.GetString("mr-construction-announce-choose-direction");
        }

        Announce(ent, message);
    }

    /// <summary>
    /// MR. Called from the construction terminal. Only people with the terminal's access may choose.
    /// </summary>
    public bool TryChooseDirection(EntityUid station, EntityUid user, EntityUid console, string direction)
    {
        if (!TryComp<MRConstructionProgressComponent>(station, out var comp)
            || !comp.ChoicePending
            || comp.Direction != null)
            return false;

        var progression = _proto.Index(comp.Progression);
        if (!progression.Directions.Any(d => d.Id == direction)
            || !_proto.TryIndex<MRConstructionDirectionPrototype>(direction, out var proto))
            return false;

        if (!_access.IsAllowed(user, console))
        {
            _popup.PopupEntity(Loc.GetString("mr-construction-choose-denied"), console, user);
            return false;
        }

        comp.Direction = proto.ID;
        comp.ChoicePending = false;

        var name = Loc.GetString(proto.Name);
        AddLog((station, comp), Loc.GetString("mr-construction-log-direction", ("direction", name), ("user", user)));
        Announce(station, Loc.GetString("mr-construction-announce-direction", ("direction", name)));
        return true;
    }

    /// <summary>
    /// MR. Chosen direction of the station, if any.
    /// </summary>
    public ProtoId<MRConstructionDirectionPrototype>? GetDirection(EntityUid station)
    {
        return TryComp<MRConstructionProgressComponent>(station, out var comp) ? comp.Direction : null;
    }

    public IReadOnlyList<MRConstructionLogEntry> GetLog(EntityUid station)
    {
        return TryComp<MRConstructionProgressComponent>(station, out var comp) ? comp.Log : [];
    }

    private void OnUiState(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreUiStateEvent args)
    {
        var state = args.State;
        var progression = _proto.Index(ent.Comp.Progression);

        state.TotalMilestones = progression.Milestones.Count;
        state.ReachedMilestones = ent.Comp.Reached.Count;
        state.NextMilestone = null;
        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            if (ent.Comp.Reached.Contains(i))
                continue;

            state.NextMilestone = progression.Milestones[i].Threshold;
            break;
        }

        state.ChosenDirection = ent.Comp.Direction is { } dir ? _proto.Index(dir).Name.Id : null;
        state.DirectionChoices.Clear();

        if (!ent.Comp.ChoicePending)
            return;

        foreach (var id in progression.Directions)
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
