using System.Linq;
using Content.Shared._Mriya.StationScore;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Hint tasks (DESIGN.md 5.3): "clean up" until the first milestone, then the tasks of every reward
/// and direction command chose, each until it is done. Milestones open by score only; tasks show the way.
/// </summary>
public sealed partial class MRConstructionProgressSystem
{
    private readonly Dictionary<(string, string), bool> _hintMatchCache = new();

    private void FillHints(Entity<MRConstructionProgressComponent> ent,
        MRConstructionProgressionPrototype progression,
        MRStationScoreBoundUserInterfaceState state)
    {
        state.Hints.Clear();

        // MR. Tasks of the next base milestone (only the first one has them: "clean up"). They go once it is reached.
        if (state.NextMilestone is { } next && FindNextMilestone(ent, progression, next) is { } milestone)
        {
            for (var i = 0; i < milestone.Tasks.Count; i++)
            {
                AddHint(ent, state, milestone.Tasks[i], $"{MathF.Round(next)}:{i}", null, false);
            }
        }

        // MR. Tasks of what command chose: they stay until done, then go for good.
        foreach (var id in ent.Comp.Chosen)
        {
            var direction = _proto.Index(id);
            for (var i = 0; i < direction.Tasks.Count; i++)
            {
                AddHint(ent, state, direction.Tasks[i], $"direction:{id}:{i}", direction.Name.Id, true);
            }
        }

        foreach (var id in ent.Comp.TakenOrder)
        {
            var reward = _proto.Index(id);
            // MR. $room in task texts: the reward name, or the room type for "build the room".
            var tasks = reward.Tasks;
            var room = reward.Name.Id;
            if (tasks.Count == 0 && RoomTask(reward) is { } roomTask)
            {
                tasks = [roomTask];
                room = _proto.Index(reward.RoomType!.Value).Name.Id;
            }

            for (var i = 0; i < tasks.Count; i++)
            {
                // MR. A "room + equipment" task names its room type.
                var taskRoom = tasks[i].Conditions.OfType<MRHintRoomCondition>().FirstOrDefault() is { } roomCondition
                    ? _proto.Index(roomCondition.RoomType).Name.Id
                    : room;
                AddHint(ent, state, tasks[i], $"reward:{id}:{i}", taskRoom, true);
            }
        }
    }

    /// <summary>
    /// MR. One task with its condition lines. A task of a choice that is done is remembered and
    /// shown done this one time; after that it is gone, even if the condition breaks later.
    /// </summary>
    private void AddHint(Entity<MRConstructionProgressComponent> ent,
        MRStationScoreBoundUserInterfaceState state,
        MRHintTask task,
        string key,
        string? room,
        bool persistent)
    {
        if (persistent && ent.Comp.HintsDone.Contains(key))
            return;

        var data = new MRHintTaskData
        {
            Key = key,
            Name = task.Name,
            Description = task.Description?.Id,
            Advice = task.Conditions.Count == 0,
            Room = room,
        };

        for (var i = 0; i < task.Conditions.Count; i++)
        {
            AddLines(ent, state, task.Conditions[i], data.Lines, $"{key}:{i}");
        }

        data.Done = !data.Advice && data.Lines.All(l => l.Done);
        if (persistent && data.Done)
            ent.Comp.HintsDone.Add(key);

        state.Hints.Add(data);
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
    /// MR. A taken reward without its own tasks: "build the room", checked by its room type.
    /// </summary>
    private static MRHintTask? RoomTask(MRConstructionRewardPrototype reward)
    {
        if (reward.RoomType is not { } roomType)
            return null;

        var task = new MRHintTask
        {
            Name = "mr-hint-build-room",
            Description = "mr-hint-build-room-desc",
        };
        task.Conditions.Add(new MRHintRoomCondition { RoomType = roomType });
        return task;
    }

    private void AddLines(Entity<MRConstructionProgressComponent> ent,
        MRStationScoreBoundUserInterfaceState state,
        MRHintCondition condition,
        List<MRHintLineData> lines,
        string? key = null)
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
            case MRHintRoomCondition room:
                AddRoomEquipmentLines(ent, room, lines);
                break;
            case MRHintEntitiesCondition entities:
            {
                var found = CountEntities(ent, entities);
                if (entities.NewOnly && key != null)
                    found -= ent.Comp.HintBaselines.GetValueOrDefault(key);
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

    /// <summary>
    /// MR. "Room + equipment": the beacon, then each piece of equipment in the best room with that beacon
    /// (the one with the most equipment complete).
    /// </summary>
    private void AddRoomEquipmentLines(EntityUid station, MRHintRoomCondition condition, List<MRHintLineData> lines)
    {
        var score = EntityManager.System<MRStationScoreSystem>();
        var rooms = TryComp<MRStationScoreComponent>(station, out var scoreComp)
            ? scoreComp.RoomSnapshots.Where(r => r.RoomType == condition.RoomType).ToList()
            : new List<MRRoomSnapshot>();

        int[]? best = null;
        var bestLights = 0;
        var bestMet = -1;
        foreach (var room in rooms)
        {
            var counts = condition.Equipment.Select(e => score.CountEquipment(room.Entities, e)).ToArray();
            var met = counts.Where((c, i) => c >= condition.Equipment[i].Count).Count()
                      + (room.Lights >= condition.Lights ? 1 : 0);
            if (met <= bestMet)
                continue;

            bestMet = met;
            best = counts;
            bestLights = room.Lights;
        }

        lines.Add(new MRHintLineData
        {
            Text = "mr-hint-line-room-beacon",
            Name = _proto.Index(condition.RoomType).Name,
            YesNo = true,
            Done = rooms.Count > 0,
        });

        for (var i = 0; i < condition.Equipment.Count; i++)
        {
            var entry = condition.Equipment[i];
            var found = best?[i] ?? 0;
            lines.Add(new MRHintLineData
            {
                Text = "mr-hint-line-items",
                Name = entry.Name,
                Current = Math.Min(found, entry.Count),
                Needed = entry.Count,
                Done = found >= entry.Count,
            });
        }

        if (condition.Lights > 0)
        {
            lines.Add(new MRHintLineData
            {
                Text = "mr-hint-line-room-lights",
                Current = Math.Min(bestLights, condition.Lights),
                Needed = condition.Lights,
                Done = bestLights >= condition.Lights,
            });
        }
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
    /// MR. When a reward or direction is chosen: how many things its item conditions already find,
    /// so only what is added later counts.
    /// </summary>
    private void RecordBaselines(EntityUid station, List<MRHintTask> tasks, string prefix)
    {
        if (!TryComp<MRConstructionProgressComponent>(station, out var comp))
            return;

        for (var t = 0; t < tasks.Count; t++)
        {
            for (var c = 0; c < tasks[t].Conditions.Count; c++)
            {
                if (tasks[t].Conditions[c] is MRHintEntitiesCondition { NewOnly: true } entities)
                    comp.HintBaselines[$"{prefix}:{t}:{c}"] = CountEntities(station, entities);
            }
        }
    }

    /// <summary>
    /// MR. Entities of these prototypes (or their children) on the station grids. Placed: standing on the floor,
    /// away from the reward point.
    /// </summary>
    private int CountEntities(EntityUid station, MRHintEntitiesCondition condition)
    {
        _scoredGridCache.Clear();
        var rewardPoint = condition.Placed ? GetRewardCoordinates(station) : EntityCoordinates.Invalid;
        var count = 0;
        var query = EntityQueryEnumerator<MetaDataComponent, TransformComponent>();
        while (query.MoveNext(out _, out var meta, out var xform))
        {
            if (meta.EntityPrototype is not { } proto
                || xform.GridUid is not { } grid
                || _station.GetOwningStation(grid) != station
                || !IsScoredGridCached(station, grid))
                continue;

            if (condition.Anchored && !xform.Anchored)
                continue;

            if (condition.Placed)
            {
                if (xform.ParentUid != grid)
                    continue;

                if (rewardPoint.IsValid(EntityManager)
                    && rewardPoint.EntityId == grid
                    && (xform.Coordinates.Position - rewardPoint.Position).Length() < condition.RewardRadius)
                    continue;
            }

            foreach (var want in condition.Prototypes)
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

    private readonly Dictionary<EntityUid, bool> _scoredGridCache = new();

    private bool IsScoredGridCached(EntityUid station, EntityUid grid)
    {
        if (!_scoredGridCache.TryGetValue(grid, out var scored))
            _scoredGridCache[grid] = scored = EntityManager.System<MRStationScoreSystem>().IsScoredGrid(station, grid);
        return scored;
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
