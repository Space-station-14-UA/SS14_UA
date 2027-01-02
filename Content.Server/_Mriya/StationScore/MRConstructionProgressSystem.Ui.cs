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
/// MR. Progress part of the construction terminal state: choices, next milestone preview, history.
/// </summary>
public sealed partial class MRConstructionProgressSystem
{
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
}
