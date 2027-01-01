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
/// MR. Milestones: checks the score against the base ladder, the chosen branch and the mix, and offers choices.
/// </summary>
public sealed partial class MRConstructionProgressSystem
{
    private void OnScoreCalculated(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreCalculatedEvent args)
    {
        TakeSnapshot(ent, args.Score);

        // MR. Every threshold is compared with one value (see GetLadderScore).
        var score = GetLadderScore(ent, args.Score);
        CheckBase(ent, score);
        CheckBranch(ent, score);
        CheckMix(ent, score);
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
                ("direction", name), ("step", MRNumberFormat.Format(progression.MixStep))));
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

        var rounded = MRNumberFormat.Format(threshold);

        // MR. The base ladder already announced this threshold; the branch only adds its kit and tasks.
        if (branch)
        {
            AddLog(ent, Loc.GetString("mr-construction-log-branch-milestone",
                ("threshold", rounded), ("count", milestone.Spawns.Count), ("rooms", milestone.Rooms.Count)));
            return;
        }

        AddLog(ent, Loc.GetString("mr-construction-log-milestone", ("threshold", rounded), ("money", milestone.Money), ("moneyText", MRNumberFormat.Format(milestone.Money))));

        // MR. A milestone with rewards to pick announces the pick instead (AddOffer).
        if ((milestone.Money != 0 || milestone.Spawns.Count > 0) && milestone.Offer.Count == 0)
            Announce(ent, Loc.GetString("mr-construction-announce-milestone",
                ("milestone", MilestoneName(milestone.Name, threshold))));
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
}
