using Content.Shared.Construction.Components;
using Content.Shared.Containers;
using Content.Shared.EntityTable;
using Content.Shared.Stacks;
using Content.Shared.Storage;
using Content.Shared.Storage.Components;
using Robust.Shared.Prototypes;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. What a reward gives, item by item, taken from the prototypes (names as in the game):
/// crates and kits are opened one level, stacks are counted in pieces, flatpacks show the machine inside.
/// Only for showing the cards in the terminal: the rewards themselves are given by the server.
/// </summary>
public sealed class MRRewardContentsSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IComponentFactory _factory = default!;

    public List<(string Name, int Count)> Describe(IEnumerable<string> spawns)
    {
        var result = new List<(string Name, int Count)>();

        void Add(string id, int count)
        {
            if (count <= 0 || !_proto.TryIndex<EntityPrototype>(id, out var entity))
                return;

            var name = entity.Name;
            if (entity.TryGetComponent<FlatpackComponent>(out var flatpack, _factory)
                && flatpack.Entity is { } inside
                && _proto.TryIndex<EntityPrototype>(inside, out var machine))
            {
                name = Loc.GetString("mr-station-score-contents-flatpack", ("name", machine.Name));
            }
            else if (entity.TryGetComponent<StackComponent>(out var stack, _factory))
            {
                count *= Math.Max(1, stack.Count);
            }

            // MR. Items with no Ukrainian name in the game (or a spawner name) get one from options.ftl.
            if (Loc.TryGetString($"mr-reward-item-{id}", out var custom))
                name = custom;

            for (var i = 0; i < result.Count; i++)
            {
                if (result[i].Name != name)
                    continue;

                result[i] = (name, result[i].Count + count);
                return;
            }

            result.Add((name, count));
        }

        foreach (var id in spawns)
        {
            if (!_proto.TryIndex<EntityPrototype>(id, out var entity))
                continue;

            if (entity.TryGetComponent<StorageFillComponent>(out var fill, _factory) && fill.Contents.Count > 0)
            {
                foreach (var entry in fill.Contents)
                {
                    if (entry.PrototypeId is { } item && entry.SpawnProbability >= 1f)
                        Add(item, entry.Amount);
                }

                continue;
            }

            if (entity.TryGetComponent<EntityTableContainerFillComponent>(out var table, _factory)
                && table.Containers.Count > 0)
            {
                foreach (var selector in table.Containers.Values)
                {
                    foreach (var (spawn, average) in selector.AverageSpawns(EntityManager, _proto, new EntityTableContext()))
                    {
                        Add(spawn, (int) Math.Round(average));
                    }
                }

                continue;
            }

            Add(id, 1);
        }

        return result;
    }
}
