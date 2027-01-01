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
/// MR. Room types given by station beacons: the beacon names the type, the room also needs its equipment.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    /// <summary>
    /// MR. Normalized beacon aliases of every room type (its own name included), DESIGN.md 4.3.
    /// </summary>
    private List<(string Alias, MRRoomTypePrototype Type)> BuildBeaconAliases(List<MRRoomTypePrototype> roomTypes)
    {
        var aliases = new List<(string, MRRoomTypePrototype)>();
        foreach (var type in roomTypes)
        {
            aliases.Add((NormalizeBeacon(Loc.GetString(type.Name)), type));
            foreach (var alias in type.BeaconAliases)
            {
                aliases.Add((NormalizeBeacon(alias), type));
            }
        }

        return aliases;
    }

    /// <summary>
    /// MR. Lower case, apostrophes unified, everything that is not a letter or digit becomes one space.
    /// </summary>
    public static string NormalizeBeacon(string text)
    {
        var builder = new StringBuilder(text.Length);
        var space = true;
        foreach (var raw in text.ToLowerInvariant())
        {
            var c = raw is '’' or 'ʼ' or '`' or '‘' ? '\'' : raw;
            if (char.IsLetterOrDigit(c) || c == '\'')
            {
                builder.Append(c);
                space = false;
            }
            else if (!space)
            {
                builder.Append(' ');
                space = true;
            }
        }

        return builder.ToString().Trim();
    }

    /// <summary>
    /// MR. Room type named by a beacon text: an exact alias first, then the longest alias found as whole words.
    /// Null if nothing matches or two types match equally well.
    /// </summary>
    public static MRRoomTypePrototype? MatchBeacon(string text, List<(string Alias, MRRoomTypePrototype Type)> aliases)
    {
        var normalized = NormalizeBeacon(text);
        if (normalized.Length == 0)
            return null;

        MRRoomTypePrototype? exact = null;
        foreach (var (alias, type) in aliases)
        {
            if (alias != normalized)
                continue;

            if (exact != null && exact != type)
                return null;

            exact = type;
        }

        if (exact != null)
            return exact;

        var padded = $" {normalized} ";
        MRRoomTypePrototype? best = null;
        var bestLength = 0;
        var ambiguous = false;
        foreach (var (alias, type) in aliases)
        {
            if (alias.Length == 0 || alias.Length < bestLength || !padded.Contains($" {alias} "))
                continue;

            if (alias.Length > bestLength)
            {
                best = type;
                bestLength = alias.Length;
                ambiguous = false;
            }
            else if (best != type)
            {
                ambiguous = true;
            }
        }

        return ambiguous ? null : best;
    }

    /// <summary>
    /// MR. A station beacon in the room names its type, whatever the equipment (DESIGN.md 4.3).
    /// Still required: the beacon is anchored, the room has enough tiles and power if the type needs it.
    /// Different types in one room count none. Returns false when no beacon gave a type.
    /// </summary>
    private bool EvaluateBeacons(EntityUid station,
        GridData grid,
        Region region,
        List<MRRoomTypePrototype> roomTypes,
        List<(string Alias, MRRoomTypePrototype Type)> aliases)
    {
        var room = region.Data;
        var found = new HashSet<MRRoomTypePrototype>();
        string? unknown = null;
        string? loose = null;
        foreach (var uid in region.Entities)
        {
            if (!TryComp<NavMapBeaconComponent>(uid, out var beacon))
                continue;

            var text = beacon.Text
                       ?? (beacon.DefaultText is { } locId ? Loc.GetString(locId) : MetaData(uid).EntityName);
            if (!Transform(uid).Anchored)
            {
                loose = text;
                continue;
            }

            if (MatchBeacon(text, aliases) is { } type)
                found.Add(type);
            else
                unknown = text;
        }

        if (found.Count == 0)
        {
            if (unknown != null)
                SetBeaconProblem(room, "mr-station-score-beacon-unknown", unknown);
            else if (loose != null)
                SetBeaconProblem(room, "mr-station-score-beacon-loose", loose);
            return false;
        }

        if (found.Count > 1)
        {
            SetBeaconProblem(room, "mr-station-score-beacon-conflict",
                string.Join(", ", found.Select(t => Loc.GetString(t.Name))));
            return false;
        }

        var match = found.First();
        if (region.Tiles.Count < match.MinTiles)
        {
            SetBeaconProblem(room, "mr-station-score-beacon-small", Loc.GetString(match.Name));
            room.BeaconMinTiles = match.MinTiles;
            return false;
        }

        if (match.RequirePower && !HasPower(grid, region))
        {
            SetBeaconProblem(room, "mr-station-score-beacon-power", Loc.GetString(match.Name));
            return false;
        }

        // MR. The beacon names the room for tasks, but the bonus needs the room's equipment too.
        region.BeaconTypeId = match.ID;
        if (FindMissingEquipment(grid, region, match) is { } missing)
        {
            SetBeaconProblem(room, "mr-station-score-beacon-equipment", Loc.GetString(match.Name));
            room.BeaconMissing = missing;
            return false;
        }

        room.TypeMultiplier = match.Multiplier * _progress.GetRoomFactor(station, match.ID);
        room.RoomType = match.Name;
        room.TypeSource = MRRoomTypeSource.Beacon;
        room.BeaconText = Loc.GetString(match.Name);
        region.RoomTypeId = match.ID;
        return true;
    }

    /// <summary>
    /// MR. Lamps inside the room or on its walls.
    /// </summary>
    private int CountLights(GridData grid, Region region)
    {
        var lit = new HashSet<EntityUid>();
        foreach (var pos in region.Tiles)
        {
            AddLights(grid, pos, lit);
            foreach (var dir in Cardinals)
            {
                var next = pos + dir.CardinalToIntVec();
                if (!region.Contains(next))
                    AddLights(grid, next, lit);
            }
        }

        return lit.Count;
    }

    /// <summary>
    /// MR. Equipment sets a beacon room needs for its bonus: the sets of the room tasks of rewards
    /// (any one of them is enough), or, if no task names this room type, the type's own equipment list.
    /// An empty result means the beacon alone is enough (standard station rooms: bridge, brig...).
    /// </summary>
    private List<(List<MRRoomEquipmentEntry> Equipment, int Lights)> GetBeaconRequirements(MRRoomTypePrototype type)
    {
        if (_beaconRequirements == null)
        {
            _beaconRequirements = new Dictionary<string, List<(List<MRRoomEquipmentEntry>, int)>>();
            var tasks = _proto.EnumeratePrototypes<MRConstructionRewardPrototype>().SelectMany(r => r.Tasks)
                .Concat(_proto.EnumeratePrototypes<MRConstructionDirectionPrototype>().SelectMany(d => d.Tasks))
                .Concat(_proto.EnumeratePrototypes<MRConstructionDirectionPrototype>()
                    .SelectMany(d => d.Milestones).SelectMany(m => m.Tasks))
                .Concat(_proto.EnumeratePrototypes<MRConstructionProgressionPrototype>()
                    .SelectMany(p => p.Milestones).SelectMany(m => m.Tasks));
            foreach (var condition in tasks.SelectMany(t => t.Conditions).OfType<MRHintRoomCondition>())
            {
                if (condition.Equipment.Count == 0 && condition.Lights <= 0)
                    continue;

                if (!_beaconRequirements.TryGetValue(condition.RoomType.Id, out var sets))
                    _beaconRequirements[condition.RoomType.Id] = sets = new();

                sets.Add((condition.Equipment, condition.Lights));
            }
        }

        if (_beaconRequirements.TryGetValue(type.ID, out var found))
            return found;

        return type.Equipment.Count > 0
            ? [(type.Equipment, 0)]
            : [];
    }

    /// <summary>
    /// MR. What the beacon room still lacks for the closest equipment set, or null if one set is complete.
    /// </summary>
    private string? FindMissingEquipment(GridData grid, Region region, MRRoomTypePrototype type)
    {
        var sets = GetBeaconRequirements(type);
        if (sets.Count == 0)
            return null;

        var lights = -1;
        string? closest = null;
        var closestCount = int.MaxValue;
        foreach (var (equipment, neededLights) in sets)
        {
            var missing = new List<string>();
            foreach (var entry in equipment)
            {
                var have = CountEquipment(region.Entities, entry);
                if (have < entry.Count)
                    missing.Add(Loc.GetString("mr-station-score-beacon-missing-item",
                        ("name", Loc.GetString(entry.Name)), ("have", have), ("need", entry.Count)));
            }

            if (neededLights > 0)
            {
                if (lights < 0)
                    lights = CountLights(grid, region);

                if (lights < neededLights)
                    missing.Add(Loc.GetString("mr-station-score-beacon-missing-lights",
                        ("have", lights), ("need", neededLights)));
            }

            if (missing.Count == 0)
                return null;

            if (missing.Count < closestCount)
            {
                closestCount = missing.Count;
                closest = string.Join(", ", missing);
            }
        }

        return closest;
    }

    private static void SetBeaconProblem(MRRoomScoreData room, string problem, string text)
    {
        room.BeaconProblem = problem;
        room.BeaconText = text;
    }

    /// <summary>
    /// MR. The room has power: a powered machine in it or a working lamp in it or on its walls.
    /// </summary>
    private bool HasPower(GridData grid, Region region)
    {
        foreach (var uid in region.Entities)
        {
            if (TryComp<ApcPowerReceiverComponent>(uid, out var power) && power.NeedsPower && power.Powered)
                return true;
        }

        foreach (var pos in region.Tiles)
        {
            if (grid.Lights.ContainsKey(pos))
                return true;

            foreach (var dir in Cardinals)
            {
                if (grid.Lights.ContainsKey(pos + dir.CardinalToIntVec()))
                    return true;
            }
        }

        return false;
    }
}
