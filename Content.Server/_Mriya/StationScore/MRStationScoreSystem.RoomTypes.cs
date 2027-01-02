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
/// MR. Room types by their working equipment.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    private void EvaluateRoomTypes(EntityUid station, Region region, List<MRRoomTypePrototype> roomTypes, MRRoomScoreData room)
    {
        if (roomTypes.Count == 0)
            return;

        var exclusive = ExclusiveEntries(roomTypes);
        var bestClosest = (Exclusive: 0, Fraction: 0f);
        foreach (var type in roomTypes)
        {
            // MR. A type without equipment is given only by a beacon.
            if (type.Equipment.Count == 0)
                continue;

            var missing = new List<MRMissingEquipmentData>();
            var satisfied = 0;
            var satisfiedExclusive = 0;

            foreach (var entry in type.Equipment)
            {
                var found = 0;
                var unpowered = 0;
                foreach (var uid in entry.RequireAnchored ? region.Anchored : region.Entities)
                {
                    if (!Matches(uid, entry))
                        continue;

                    found++;
                    if (entry.RequirePower
                        && TryComp<ApcPowerReceiverComponent>(uid, out var power)
                        && !power.Powered)
                        unpowered++;
                }

                if (found - unpowered >= entry.Count)
                {
                    satisfied++;
                    if (exclusive.Contains(entry))
                        satisfiedExclusive++;
                    continue;
                }

                missing.Add(new MRMissingEquipmentData
                {
                    Name = entry.Name,
                    Needed = entry.Count,
                    Found = found,
                    Unpowered = unpowered,
                });
            }

            var tooSmall = region.Tiles.Count < type.MinTiles;

            // MR. Everything is there but the room is too small: say so on the terminal.
            if (missing.Count == 0 && tooSmall && room.TooSmallType == null)
            {
                room.TooSmallType = type.Name;
                room.TooSmallMin = type.MinTiles;
            }

            if (missing.Count == 0 && !tooSmall)
            {
                // MR. Chosen in ResolveRoomTypes, when all rooms are seen. A room with a beacon is what
                // its beacon says (author's rule): it gets no other type by its equipment.
                if (room.BeaconProblem == null)
                    region.TypeCandidates.Add(type);
                continue;
            }

            // MR. Remember the most complete unfinished room type as a hint for the terminal and the map.
            // Only things of this type count as a sign of it: a table or a chair is in many types, so a room
            // with tables alone is not "almost a kitchen".
            var closest = (Exclusive: satisfiedExclusive, Fraction: (float) satisfied / type.Equipment.Count);
            if (satisfiedExclusive > 0 && closest.CompareTo(bestClosest) > 0)
            {
                bestClosest = closest;
                room.ClosestRoomType = type.Name;
                room.Missing = missing;
                region.ClosestType = type;
            }
        }

        // MR. A finished room type needs no hint.
        if (region.TypeCandidates.Count > 0)
        {
            room.TypeSource = MRRoomTypeSource.Equipment;
            room.ClosestRoomType = null;
            room.Missing = new();
            region.ClosestType = null;
        }
    }

    /// <summary>
    /// MR. Equipment entries whose things are in no other room type: a sign of the type.
    /// </summary>
    private static HashSet<MRRoomEquipmentEntry> ExclusiveEntries(List<MRRoomTypePrototype> roomTypes)
    {
        var owners = new Dictionary<string, HashSet<string>>();
        foreach (var type in roomTypes)
        {
            foreach (var entry in type.Equipment)
            {
                foreach (var proto in entry.Prototypes)
                {
                    if (!owners.TryGetValue(proto, out var set))
                        owners[proto] = set = new HashSet<string>();
                    set.Add(type.ID);
                }
            }
        }

        var result = new HashSet<MRRoomEquipmentEntry>();
        foreach (var type in roomTypes)
        {
            foreach (var entry in type.Equipment)
            {
                if (entry.Prototypes.All(p => owners[p].Count == 1))
                    result.Add(entry);
            }
        }

        return result;
    }

    /// <summary>
    /// MR. A room without a beacon that has the equipment of several room types (author's rule):
    /// a type the station does not have yet goes first; between equal ones, the one that needs less equipment.
    /// The chosen type gives both the name and the bonus. Rooms with one type and beacon rooms are counted first.
    /// </summary>
    private void ResolveRoomTypes(EntityUid station, List<Region> regions, HashSet<string> present)
    {
        foreach (var region in regions)
        {
            if (region.RoomTypeId is { } beaconType)
                present.Add(beaconType);
        }

        foreach (var region in regions)
        {
            if (region.TypeCandidates.Count == 1)
                SetRoomType(station, region, region.TypeCandidates[0], present);
        }

        foreach (var region in regions)
        {
            if (region.TypeCandidates.Count < 2)
                continue;

            var chosen = region.TypeCandidates
                .OrderBy(t => present.Contains(t.ID) ? 1 : 0)
                .ThenBy(t => t.Equipment.Sum(e => e.Count))
                .ThenByDescending(t => t.Multiplier)
                .ThenBy(t => t.ID)
                .First();
            SetRoomType(station, region, chosen, present);
        }
    }

    private void SetRoomType(EntityUid station, Region region, MRRoomTypePrototype type, HashSet<string> present)
    {
        // MR. Room tasks of the chosen directions get their direction factor on top.
        region.Data.TypeMultiplier = type.Multiplier * _progress.GetRoomFactor(station, type.ID);
        region.Data.RoomType = type.Name;
        region.RoomTypeId = type.ID;
        present.Add(type.ID);
    }

    /// <summary>
    /// MR. For the construction map: the equipment of the type the room is built for, what is there and
    /// what is needed. Its own type first, then the type its beacon names, then the closest unfinished type.
    /// </summary>
    private void FillEquipment(GridData grid, Region region)
    {
        var room = region.Data;
        var typeId = region.RoomTypeId ?? region.BeaconTypeId;
        var type = typeId is { } id ? _proto.Index(id) : region.ClosestType;
        if (type == null)
            return;

        room.EquipmentFor = type.Name;

        // MR. A standard room with its beacon: the beacon alone gives the bonus, nothing to list.
        if (type.BeaconAlone && room.TypeSource == MRRoomTypeSource.Beacon)
            return;

        var equipment = type.Equipment;

        // MR. A beacon room is checked by the room tasks' equipment (GetBeaconRequirements): show the closest set.
        if (region.BeaconTypeId != null && region.RoomTypeId == null || type.Equipment.Count == 0)
        {
            var best = -1;
            foreach (var (set, _) in GetBeaconRequirements(type))
            {
                var met = set.Count(e => CountEquipment(region.Entities, e) >= e.Count);
                if (met <= best)
                    continue;

                best = met;
                equipment = set;
            }
        }

        foreach (var entry in equipment)
        {
            var source = entry.RequireAnchored ? region.Anchored : region.Entities;
            room.Equipment.Add(new MRMissingEquipmentData
            {
                Name = entry.Name,
                Needed = entry.Count,
                Found = CountEquipment(source, entry),
                Unpowered = entry.RequirePower
                    ? source.Count(uid => Matches(uid, entry)
                                          && TryComp<ApcPowerReceiverComponent>(uid, out var power)
                                          && !power.Powered)
                    : 0,
            });
        }
    }

    /// <summary>
    /// MR. How much of this equipment stands among the entities (hint tasks): powered if it needs power,
    /// fixed if it must be; a stack counts as its amount.
    /// </summary>
    public int CountEquipment(IEnumerable<EntityUid> entities, MRRoomEquipmentEntry entry)
    {
        var count = 0;
        foreach (var uid in entities)
        {
            if (TerminatingOrDeleted(uid))
                continue;

            if (entry.RequireAnchored && !Transform(uid).Anchored)
                continue;

            if (!Matches(uid, entry))
                continue;

            if (entry.RequirePower
                && TryComp<ApcPowerReceiverComponent>(uid, out var power)
                && !power.Powered)
                continue;

            count += TryComp<StackComponent>(uid, out var stack) ? stack.Count : 1;
        }

        return count;
    }

    private bool Matches(EntityUid uid, MRRoomEquipmentEntry entry)
    {
        if (entry.Whitelist != null && _whitelist.IsValid(entry.Whitelist, uid))
            return true;

        if (entry.Prototypes.Count == 0 || MetaData(uid).EntityPrototype is not { } proto)
            return false;

        foreach (var wanted in entry.Prototypes)
        {
            if (!_parentCache.TryGetValue((proto.ID, wanted), out var match))
            {
                match = _proto.EnumerateAllParents<EntityPrototype>(proto.ID, includeSelf: true)
                    .Any(p => p.id == wanted.Id);
                _parentCache[(proto.ID, wanted)] = match;
            }

            if (match)
                return true;
        }

        return false;
    }
}
