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
/// MR. Choosing directions and options, claiming rewards: checks access, gives money and crates.
/// </summary>
public sealed partial class MRConstructionProgressSystem
{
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
                ("threshold", MRNumberFormat.Format(reward.Threshold)),
                ("money", reward.Money), ("moneyText", MRNumberFormat.Format(reward.Money)),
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
            ("threshold", MRNumberFormat.Format(threshold)), ("option", name), ("user", who), ("money", reward.Money), ("moneyText", MRNumberFormat.Format(reward.Money))));
        Announce(ent, Loc.GetString("mr-construction-announce-option", ("option", name), ("money", reward.Money), ("moneyText", MRNumberFormat.Format(reward.Money))));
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
            AddLog(ent, Loc.GetString("mr-construction-log-offer-empty", ("threshold", MRNumberFormat.Format(threshold))));
            return;
        }

        ent.Comp.PendingOffers.Add(new MRPendingOffer(threshold, rewards.ToList(), mix, name));

        // MR. Station announcement and a chat line: a reward can be chosen now.
        var milestone = mix
            ? Loc.GetString("mr-construction-milestone-mix", ("threshold", MRNumberFormat.Format(threshold)))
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
            ("direction", name), ("user", who), ("money", proto.AdvanceMoney), ("moneyText", MRNumberFormat.Format(proto.AdvanceMoney))));
        Announce(station, Loc.GetString("mr-construction-announce-direction",
            ("direction", name), ("money", proto.AdvanceMoney), ("moneyText", MRNumberFormat.Format(proto.AdvanceMoney))));

        // MR. The score may already be above the first milestones of the branch.
        if (TryComp<MRStationScoreComponent>(station, out var score))
            CheckBranch(ent, GetLadderScore(station, score.Score));

        return true;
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

    private static void OfferRooms(MRConstructionProgressComponent comp, List<MRRoomOffer> rooms)
    {
        foreach (var offer in rooms)
        {
            // MR. If several directions offer the same room, the highest priority wins.
            comp.RoomFactors[offer.RoomType] =
                MathF.Max(comp.RoomFactors.GetValueOrDefault(offer.RoomType, 0f), offer.Factor);
        }
    }
}
