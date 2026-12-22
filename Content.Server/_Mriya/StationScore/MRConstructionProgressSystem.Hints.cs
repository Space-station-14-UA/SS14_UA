using System.Linq;
using Content.Shared._Mriya.StationScore;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Hint tasks of the next milestone (DESIGN.md 5.3): what to do, with measurable conditions.
/// Milestones open by score only; tasks only show the way to the points.
/// </summary>
public sealed partial class MRConstructionProgressSystem
{
    private readonly Dictionary<(string, string), bool> _hintMatchCache = new();

    private void FillHints(Entity<MRConstructionProgressComponent> ent,
        MRConstructionProgressionPrototype progression,
        MRStationScoreBoundUserInterfaceState state)
    {
        state.Hints.Clear();
        if (state.NextMilestone is not { } next || FindNextMilestone(ent, progression, next) is not { } milestone)
            return;

        var tasks = milestone.Tasks.Select(t => (t, (string?) null)).ToList();
        if (tasks.Count == 0)
            tasks = RoomTasks(ent.Comp, milestone);

        for (var i = 0; i < tasks.Count; i++)
        {
            var (task, room) = tasks[i];
            var data = new MRHintTaskData
            {
                Key = $"{MathF.Round(next)}:{i}",
                Name = task.Name,
                Description = task.Description?.Id,
                Advice = task.Conditions.Count == 0,
            };

            data.Room = room;

            foreach (var condition in task.Conditions)
            {
                AddLines(ent, state, condition, data.Lines);
            }

            data.Done = !data.Advice && data.Lines.All(l => l.Done);
            state.Hints.Add(data);
        }
    }

    /// <summary>
    /// MR. The milestone that is the next goal: the next base one, or the next one of the active branch.
    /// </summary>
    private MRConstructionMilestone? FindNextMilestone(Entity<MRConstructionProgressComponent> ent,
        MRConstructionProgressionPrototype progression,
        float next)
    {
        for (var i = 0; i < progression.Milestones.Count; i++)
        {
            if (ent.Comp.Reached.Contains(i))
                continue;

            if (MathF.Abs(progression.Milestones[i].Threshold - next) < 0.01f)
                return progression.Milestones[i];
            break;
        }

        if (ent.Comp.Active is not { } active)
            return null;

        var direction = _proto.Index(active);
        for (var i = 0; i < direction.Milestones.Count; i++)
        {
            if (ent.Comp.ActiveReached.Contains(i))
                continue;

            return MathF.Abs(direction.Milestones[i].Threshold - next) < 0.01f ? direction.Milestones[i] : null;
        }

        return null;
    }

    /// <summary>
    /// MR. A branch milestone without its own tasks: "build the room" for every reward offered there.
    /// The room is checked by its room type; a reward without one gives advice.
    /// </summary>
    private List<(MRHintTask, string?)> RoomTasks(MRConstructionProgressComponent comp, MRConstructionMilestone milestone)
    {
        var tasks = new List<(MRHintTask, string?)>();
        foreach (var id in milestone.Offer)
        {
            if (!IsAvailable(comp, id))
                continue;

            var reward = _proto.Index(id);
            var task = new MRHintTask
            {
                Name = "mr-hint-build-room",
                Description = reward.RoomType != null ? "mr-hint-build-room-desc" : "mr-hint-build-room-advice",
            };

            if (reward.RoomType is { } roomType)
                task.Conditions.Add(new MRHintRoomsCondition { RoomTypes = [roomType], NewOnly = false });

            tasks.Add((task, reward.Name.Id));
        }

        return tasks;
    }

    private void AddLines(Entity<MRConstructionProgressComponent> ent,
        MRStationScoreBoundUserInterfaceState state,
        MRHintCondition condition,
        List<MRHintLineData> lines)
    {
        switch (condition)
        {
            case MRHintCleanCondition clean:
            {
                // MR. Trash cleaned of what was there (or appeared later).
                var needed = Math.Max(0, Math.Max(state.StartTrash, state.TrashCount) - clean.MaxTrash);
                var left = Math.Max(0, state.TrashCount - clean.MaxTrash);
                lines.Add(new MRHintLineData
                {
                    Text = "mr-hint-line-trash",
                    Current = needed - left,
                    Needed = needed,
                    Done = left == 0,
                });
                lines.Add(new MRHintLineData
                {
                    Text = "mr-hint-line-puddles",
                    YesNo = true,
                    Current = state.PuddleCount,
                    Done = state.PuddleCount <= clean.MaxPuddles,
                });
                break;
            }
            case MRHintRoomsCondition rooms:
                AddRoomLines(state, rooms, lines);
                break;
            case MRHintEntitiesCondition entities:
            {
                var found = CountEntities(ent, entities.Prototypes);
                lines.Add(new MRHintLineData
                {
                    Text = "mr-hint-line-items",
                    Name = entities.Name,
                    Current = Math.Min(found, entities.Count),
                    Needed = entities.Count,
                    Done = found >= entities.Count,
                });
                break;
            }
            case MRHintDirectionCondition:
                lines.Add(new MRHintLineData
                {
                    Text = "mr-hint-line-direction",
                    YesNo = true,
                    Done = ent.Comp.Chosen.Count > 0,
                });
                break;
        }
    }

    private void AddRoomLines(MRStationScoreBoundUserInterfaceState state,
        MRHintRoomsCondition condition,
        List<MRHintLineData> lines)
    {
        var types = condition.RoomTypes.Select(t => t.Id).ToHashSet();
        var minTiles = condition.MinTiles;
        if (minTiles <= 0)
            minTiles = types.Count > 0 ? condition.RoomTypes.Min(t => _proto.Index(t).MinTiles) : 1;

        int Tiles(MRRoomScoreData r) => condition.NewOnly ? r.NewTiles : r.Tiles;
        bool Typed(MRRoomScoreData r) => types.Count == 0 || r.RoomTypeId != null && types.Contains(r.RoomTypeId);

        // MR. A room of a type: the type itself already has the size and equipment rules.
        if (types.Count > 0)
        {
            var built = state.Rooms.Count(r => Typed(r) && Tiles(r) > 0);
            lines.Add(new MRHintLineData
            {
                Text = condition.Count == 1 ? "mr-hint-line-room-type" : "mr-hint-line-room-type-count",
                Name = _proto.Index(condition.RoomTypes[0]).Name,
                YesNo = condition.Count == 1,
                Current = Math.Min(built, condition.Count),
                Needed = condition.Count,
                Done = built >= condition.Count,
            });
            return;
        }

        var candidates = state.Rooms.Where(r => Tiles(r) > 0).ToList();
        if (condition.Count == 1)
        {
            // MR. The best room so far: most conditions met, then the biggest.
            int Met(MRRoomScoreData r) =>
                (Tiles(r) >= minTiles ? 1 : 0)
                + (!condition.RequireDoor || r.HasDoor ? 1 : 0)
                + (!condition.RequireLight || r.Lights > 0 ? 1 : 0)
                + (!condition.RequirePower || r.Powered ? 1 : 0);

            var best = candidates.OrderByDescending(Met).ThenByDescending(Tiles).FirstOrDefault();
            var tiles = best == null ? 0 : Tiles(best);
            lines.Add(new MRHintLineData
            {
                Text = "mr-hint-line-room-tiles",
                Current = Math.Min(tiles, minTiles),
                Needed = minTiles,
                Done = tiles >= minTiles,
            });

            if (condition.RequireDoor)
                lines.Add(YesNo("mr-hint-line-room-door", best?.HasDoor == true));
            if (condition.RequireLight)
                lines.Add(YesNo("mr-hint-line-room-light", best != null && best.Lights > 0));
            if (condition.RequirePower)
                lines.Add(YesNo("mr-hint-line-room-power", best?.Powered == true));
            return;
        }

        var big = candidates.Where(r => Tiles(r) >= minTiles).ToList();
        lines.Add(Count("mr-hint-line-rooms", big.Count, condition.Count, minTiles));
        if (condition.RequireDoor)
            lines.Add(Count("mr-hint-line-rooms-door", big.Count(r => r.HasDoor), condition.Count, minTiles));
        if (condition.RequireLight)
            lines.Add(Count("mr-hint-line-rooms-light", big.Count(r => r.Lights > 0), condition.Count, minTiles));
        if (condition.RequirePower)
            lines.Add(Count("mr-hint-line-rooms-power", big.Count(r => r.Powered), condition.Count, minTiles));
    }

    private static MRHintLineData YesNo(string text, bool done)
    {
        return new MRHintLineData { Text = text, YesNo = true, Done = done };
    }

    private static MRHintLineData Count(string text, int current, int needed, int minTiles)
    {
        return new MRHintLineData
        {
            Text = text,
            Current = Math.Min(current, needed),
            Needed = needed,
            Name = minTiles.ToString(),
            Done = current >= needed,
        };
    }

    /// <summary>
    /// MR. Entities of these prototypes (or their children) on the station grids.
    /// </summary>
    private int CountEntities(EntityUid station, List<EntProtoId> prototypes)
    {
        var count = 0;
        var query = EntityQueryEnumerator<MetaDataComponent, TransformComponent>();
        while (query.MoveNext(out _, out var meta, out var xform))
        {
            if (meta.EntityPrototype is not { } proto
                || xform.GridUid is not { } grid
                || _station.GetOwningStation(grid) != station)
                continue;

            foreach (var want in prototypes)
            {
                if (HintMatches(proto, want))
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }

    private bool HintMatches(EntityPrototype proto, EntProtoId want)
    {
        if (proto.ID == want.Id)
            return true;

        var key = (proto.ID, want.Id);
        if (_hintMatchCache.TryGetValue(key, out var cached))
            return cached;

        var result = false;
        foreach (var (parent, _) in _proto.EnumerateAllParents<EntityPrototype>(proto.ID))
        {
            if (parent == want.Id)
            {
                result = true;
                break;
            }
        }

        _hintMatchCache[key] = result;
        return result;
    }
}
