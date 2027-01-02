using System.Linq;
using System.Text;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Chat.Managers;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Atmos;
using Content.Shared.Doors.Components;
using Content.Shared.Fluids.Components;
using Content.Shared.Light.Components;
using Content.Shared.Maps;
using Content.Shared.Pinpointer;
using Content.Shared.Stacks;
using Content.Shared.Station.Components;
using Content.Shared.Whitelist;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Room categories by content, neighbour bonuses and room complexes.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    private void BuildCategoryIndex(MRStationScoreConfigPrototype config, List<MRRoomCategoryPrototype> categories)
    {
        _categoryItemIndex.Clear();
        _categoryMatchCache.Clear();
        _pairBonus.Clear();

        for (var c = 0; c < categories.Count; c++)
        {
            for (var i = 0; i < categories[c].Items.Count; i++)
            {
                var id = categories[c].Items[i].Prototype.Id;
                if (!_categoryItemIndex.TryGetValue(id, out var list))
                    _categoryItemIndex[id] = list = new();

                list.Add((c, i));
            }
        }

        foreach (var pair in config.AdjacencyPairs)
        {
            var a = categories.FindIndex(c => c.ID == pair.A.Id);
            var b = categories.FindIndex(c => c.ID == pair.B.Id);
            if (a < 0 || b < 0 || !config.AdjacencyBonus.TryGetValue(pair.Evidence, out var bonus))
                continue;

            _pairBonus[(a, b)] = bonus;
            _pairBonus[(b, a)] = bonus;
        }
    }

    /// <summary>
    /// MR. Category items an entity counts as: its prototype or any of its parents is listed, like in <see cref="Matches"/>.
    /// </summary>
    private List<(int Category, int Item)>? GetCategoryMatches(EntityUid uid)
    {
        if (MetaData(uid).EntityPrototype is not { } proto)
            return null;

        if (_categoryMatchCache.TryGetValue(proto.ID, out var matches))
            return matches;

        matches = new();
        foreach (var (id, _) in _proto.EnumerateAllParents<EntityPrototype>(proto.ID, includeSelf: true))
        {
            if (!_categoryItemIndex.TryGetValue(id, out var items))
                continue;

            foreach (var item in items)
            {
                if (!matches.Contains(item))
                    matches.Add(item);
            }
        }

        _categoryMatchCache[proto.ID] = matches;
        return matches;
    }

    /// <summary>
    /// MR. Recognizes a room by its content. For every category: completeness = part of the category
    /// weight the room has (each item counts up to its cap, machines only when powered);
    /// purity = part of the dominant category in the weight of all categories in the room.
    /// </summary>
    private void ClassifyRoom(Region region, List<MRRoomCategoryPrototype> categories, MRStationScoreConfigPrototype config)
    {
        var room = region.Data;
        if (categories.Count == 0)
            return;

        var found = new int[categories.Count][];
        var unpowered = new int[categories.Count][];
        for (var c = 0; c < categories.Count; c++)
        {
            found[c] = new int[categories[c].Items.Count];
            unpowered[c] = new int[categories[c].Items.Count];
        }

        foreach (var uid in region.Entities)
        {
            var off = false;
            if (TryComp<ApcPowerReceiverComponent>(uid, out var power))
            {
                if (power.Powered)
                    room.Powered = true;
                else
                    off = true;
            }

            if (GetCategoryMatches(uid) is not { } matches)
                continue;

            foreach (var (c, i) in matches)
            {
                if (off)
                    unpowered[c][i]++;
                else
                    found[c][i]++;
            }
        }

        var achieved = new float[categories.Count];
        var totals = new float[categories.Count];
        var sum = 0f;
        var best = -1;
        for (var c = 0; c < categories.Count; c++)
        {
            var items = categories[c].Items;
            for (var i = 0; i < items.Count; i++)
            {
                var cap = Math.Max(1, items[i].Cap);
                totals[c] += items[i].Weight;
                achieved[c] += items[i].Weight * Math.Min(found[c][i], cap) / cap;
            }

            sum += achieved[c];
            if (achieved[c] > 0 && (best < 0 || achieved[c] > achieved[best]))
                best = c;
        }

        if (best < 0 || sum <= 0 || totals[best] <= 0)
            return;

        var category = categories[best];
        room.Category = category.Name;
        room.CategoryBase = category.Multiplier;
        room.Completeness = achieved[best] / totals[best];
        room.Purity = achieved[best] / sum;

        for (var i = 0; i < category.Items.Count; i++)
        {
            room.CategoryItems.Add(new MRCategoryItemData
            {
                Prototype = category.Items[i].Prototype.Id,
                Found = found[best][i],
                Cap = Math.Max(1, category.Items[i].Cap),
                Unpowered = unpowered[best][i],
                Weight = category.Items[i].Weight,
            });
        }

        for (var c = 0; c < categories.Count; c++)
        {
            if (c != best && achieved[c] > 0)
                room.OtherCategories.Add(new MRCategoryShareData { Category = categories[c].Name, Share = achieved[c] / sum });
        }

        room.OtherCategories.Sort((a, b) => b.Share.CompareTo(a.Share));

        room.CategoryRecognized = region.Tiles.Count >= config.CategoryMinTiles
                                  && room.Completeness >= config.MinCompleteness
                                  && room.Purity >= config.MinPurity;
        if (!room.CategoryRecognized)
            return;

        region.Category = best;
        room.CategoryMultiplier = MathF.Max(1f, category.Multiplier * room.Completeness * room.Purity);
    }

    /// <summary>
    /// MR. Recognized rooms of a listed category pair connected by a door both get the pair bonus,
    /// if both are complete enough and powered. Each pair of rooms counts once, the total per room is capped.
    /// </summary>
    private void ApplyAdjacency(GridData grid,
        Dictionary<Vector2i, Region> tileRegion,
        List<Region> regions,
        List<MRRoomCategoryPrototype> categories,
        MRStationScoreConfigPrototype config)
    {
        if (_pairBonus.Count == 0)
            return;

        var seen = new HashSet<(Region, Region)>();
        var near = new List<Region>(4);
        foreach (var door in grid.Doors)
        {
            near.Clear();
            foreach (var dir in Cardinals)
            {
                if (tileRegion.TryGetValue(door + dir.CardinalToIntVec(), out var region)
                    && region.Category >= 0
                    && !near.Contains(region))
                    near.Add(region);
            }

            for (var i = 0; i < near.Count; i++)
            {
                for (var j = i + 1; j < near.Count; j++)
                {
                    var a = near[i];
                    var b = near[j];
                    if (seen.Contains((b, a)) || !seen.Add((a, b)))
                        continue;

                    if (!_pairBonus.TryGetValue((a.Category, b.Category), out var bonus))
                        continue;

                    var status = MRNeighbourStatus.Bonus;
                    if (a.Data.Completeness < config.AdjacencyMinCompleteness
                        || b.Data.Completeness < config.AdjacencyMinCompleteness)
                        status = MRNeighbourStatus.LowCompleteness;
                    else if (!a.Data.Powered || !b.Data.Powered)
                        status = MRNeighbourStatus.NoPower;

                    AddNeighbour(a, categories[b.Category], bonus, status);
                    AddNeighbour(b, categories[a.Category], bonus, status);
                }
            }
        }

        foreach (var region in regions)
        {
            region.Data.AdjacencyBonus = MathF.Min(region.RawBonus, config.MaxAdjacencyBonus);
        }
    }

    /// <summary>
    /// MR. Finished room types joined by doors directly to each other form groups. A group that has
    /// the required and enough different member types of an offered complex gives every member room its bonus.
    /// </summary>
    private void ApplyComplexes(EntityUid station, GridData grid, Dictionary<Vector2i, Region> tileRegion)
    {
        var offered = _progress.GetComplexes(station);
        if (offered.Count == 0)
            return;

        // MR. Union of rooms with a finished type that share a door.
        var parent = new Dictionary<Region, Region>();
        Region Find(Region r)
        {
            while (parent[r] != r)
                r = parent[r] = parent[parent[r]];
            return r;
        }

        foreach (var region in tileRegion.Values)
        {
            if (region.RoomTypeId != null)
                parent.TryAdd(region, region);
        }

        var near = new List<Region>(4);
        foreach (var door in grid.Doors)
        {
            near.Clear();
            foreach (var dir in Cardinals)
            {
                if (tileRegion.TryGetValue(door + dir.CardinalToIntVec(), out var region)
                    && region.RoomTypeId != null
                    && !near.Contains(region))
                    near.Add(region);
            }

            for (var i = 1; i < near.Count; i++)
            {
                parent[Find(near[i])] = Find(near[0]);
            }
        }

        var groups = parent.Keys.GroupBy(Find).Select(g => g.ToList()).ToList();
        foreach (var complexId in offered)
        {
            var complex = _proto.Index(complexId);
            foreach (var group in groups)
            {
                var members = group.Where(r => complex.Members.Contains(r.RoomTypeId!.Value)).ToList();
                var types = members.Select(r => r.RoomTypeId!.Value).ToHashSet();
                if (types.Count < complex.MinRooms || !complex.Required.All(types.Contains))
                    continue;

                foreach (var room in members)
                {
                    if (complex.Bonus <= room.Data.ComplexBonus)
                        continue;

                    room.Data.ComplexBonus = complex.Bonus;
                    room.Data.Complex = complex.Name;
                }
            }
        }
    }

    private static void AddNeighbour(Region region, MRRoomCategoryPrototype other, float bonus, MRNeighbourStatus status)
    {
        region.Data.Neighbours.Add(new MRNeighbourData
        {
            Category = other.Name,
            Bonus = bonus,
            Status = status,
        });

        if (status == MRNeighbourStatus.Bonus)
            region.RawBonus += bonus;
    }
}
