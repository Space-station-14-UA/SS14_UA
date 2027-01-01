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

        var bestClosest = 0;
        foreach (var type in roomTypes)
        {
            // MR. A type without equipment is given only by a beacon.
            if (type.Equipment.Count == 0)
                continue;

            var missing = new List<MRMissingEquipmentData>();
            var satisfied = 0;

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
                // MR. Room tasks of the chosen directions get their direction factor on top.
                var multiplier = type.Multiplier * _progress.GetRoomFactor(station, type.ID);
                if (multiplier > room.TypeMultiplier)
                {
                    room.TypeMultiplier = multiplier;
                    room.RoomType = type.Name;
                    region.RoomTypeId = type.ID;
                }

                continue;
            }

            // MR. Remember the most complete unfinished room type as a hint for the terminal.
            if (satisfied > bestClosest || satisfied > 0 && room.ClosestRoomType == null)
            {
                bestClosest = satisfied;
                room.ClosestRoomType = type.Name;
                room.Missing = missing;
            }
        }

        // MR. A finished room type needs no hint.
        if (room.RoomType != null)
        {
            room.TypeSource = MRRoomTypeSource.Equipment;
            room.ClosestRoomType = null;
            room.Missing = new();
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
