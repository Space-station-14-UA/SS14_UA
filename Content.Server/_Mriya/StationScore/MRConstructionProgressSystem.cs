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
    [Dependency] private MRStationScoreSystem _score = default!;

    private static readonly Color AnnouncementColor = Color.Gold;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MRConstructionProgressComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreCalculatedEvent>(OnScoreCalculated);
        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreUiStateEvent>(OnUiState);
        SubscribeLocalEvent<RoundEndTextAppendEvent>(OnRoundEndText);
    }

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
            : Loc.GetString("mr-construction-milestone-default", ("threshold", MRNumberFormat.Format(threshold)));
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
