using Content.Server.Power.Components;
using Content.Shared._Mriya.StationScore;
using Robust.Shared.Prototypes;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Passive score bonuses of the chosen directions (DESIGN.md 5.2, "Вибір напрямку на 1000"):
/// engineering counts working types of power generation, agrarian counts cold storage,
/// entertainment counts wood. All numbers are in the direction prototypes.
/// </summary>
public sealed partial class MRPassiveBonusSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;

    // MR. "Is this prototype one of these (or their child)" for one calculation.
    private readonly Dictionary<(string, string), bool> _matchCache = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<MRConstructionProgressComponent, MRStationScoreBonusEvent>(OnBonus);
    }

    private void OnBonus(Entity<MRConstructionProgressComponent> ent, ref MRStationScoreBonusEvent args)
    {
        _matchCache.Clear();

        foreach (var directionId in ent.Comp.Chosen)
        {
            foreach (var bonus in _proto.Index(directionId).PassiveBonuses)
            {
                var (value, count) = bonus switch
                {
                    MRPowerTypesBonus power => PowerTypes(power, args.Grids),
                    MRColdStorageBonus cold => ColdStorage(cold, args),
                    MRWoodBonus wood => Wood(wood, args),
                    _ => (0f, 0),
                };

                if (bonus.Cap > 0)
                    value = MathF.Min(value, bonus.Cap);

                args.Bonus += value;
                args.Lines.Add(new MRPassiveBonusData
                {
                    Name = bonus.Name,
                    Value = value,
                    Cap = bonus.Cap,
                    Count = count,
                });
            }
        }
    }

    /// <summary>
    /// MR. Each type counts once, if at least one generator of it gives power now.
    /// </summary>
    private (float, int) PowerTypes(MRPowerTypesBonus bonus, HashSet<EntityUid> grids)
    {
        var working = new HashSet<int>();
        var other = false;
        var query = EntityQueryEnumerator<TransformComponent, MetaDataComponent>();
        while (query.MoveNext(out var uid, out var xform, out var meta))
        {
            if (xform.GridUid is not { } grid || !grids.Contains(grid) || meta.EntityPrototype is not { } proto)
                continue;

            var listed = false;
            for (var i = 0; i < bonus.Types.Count; i++)
            {
                if (!Matches(proto.ID, bonus.Types[i].Prototypes))
                    continue;

                listed = true;
                if (!working.Contains(i) && Supplies(uid, bonus.MinSupply))
                    working.Add(i);
            }

            // MR. No exceptions: any other generator that gives power counts as one more type.
            // Only real generators (power suppliers), not batteries, substations or APCs.
            if (!listed && !other && bonus.OtherName != null
                && TryComp<PowerSupplierComponent>(uid, out var supplier)
                && SupplierWorks(supplier, bonus.MinSupply))
                other = true;
        }

        var count = working.Count + (other ? 1 : 0);
        return (count * bonus.PerType, count);
    }

    private bool Supplies(EntityUid uid, float min)
    {
        if (TryComp<PowerSupplierComponent>(uid, out var supplier) && SupplierWorks(supplier, min))
            return true;

        // MR. Radiation collectors and tesla coils charge a battery instead of supplying directly.
        return TryComp<PowerNetworkBatteryComponent>(uid, out var battery) && battery.CurrentSupply >= min;
    }

    /// <summary>
    /// MR. A generator works only when it is connected to a power net and really gives power now,
    /// not just could give it: an unwired or idle generator does not count.
    /// </summary>
    private static bool SupplierWorks(PowerSupplierComponent supplier, float min)
    {
        return supplier.Enabled && supplier.Net != null && supplier.CurrentSupply >= min;
    }

    /// <summary>
    /// MR. Cold boxes and lockers anywhere on the station grids (loose ones too), plus finished cold storage rooms.
    /// </summary>
    private (float, int) ColdStorage(MRColdStorageBonus bonus, MRStationScoreBonusEvent args)
    {
        var storages = 0;
        var query = EntityQueryEnumerator<TransformComponent, MetaDataComponent>();
        while (query.MoveNext(out _, out var xform, out var meta))
        {
            if (xform.GridUid is { } grid
                && args.Grids.Contains(grid)
                && meta.EntityPrototype is { } proto
                && Matches(proto.ID, bonus.Storages))
                storages++;
        }

        var rooms = 0;
        if (bonus.RoomType is { } roomTypeId)
        {
            var name = _proto.Index(roomTypeId).Name.Id;
            foreach (var room in args.Rooms)
            {
                if (room.RoomType == name)
                    rooms++;
            }
        }

        return (storages * bonus.PerStorage + rooms * bonus.PerRoom, storages + rooms);
    }

    /// <summary>
    /// MR. Wooden floor inside closed rooms and wooden objects on the station grids.
    /// </summary>
    private (float, int) Wood(MRWoodBonus bonus, MRStationScoreBonusEvent args)
    {
        var value = 0f;
        var count = 0;
        foreach (var (tile, extra) in bonus.Tiles)
        {
            var tiles = args.EnclosedTiles.GetValueOrDefault(tile);
            value += tiles * extra;
            count += tiles;
        }

        if (bonus.Objects.Count == 0)
            return (value, count);

        var query = EntityQueryEnumerator<TransformComponent, MetaDataComponent>();
        while (query.MoveNext(out _, out var xform, out var meta))
        {
            if (xform.GridUid is not { } grid || !args.Grids.Contains(grid) || meta.EntityPrototype is not { } proto)
                continue;

            foreach (var entry in bonus.Objects)
            {
                if (!Matches(proto.ID, [entry.Prototype]))
                    continue;

                value += entry.Bonus;
                count++;
                break;
            }
        }

        return (value, count);
    }

    /// <summary>
    /// MR. True if the prototype is one of the wanted ones or inherits from one of them.
    /// </summary>
    private bool Matches(string proto, List<EntProtoId> wanted)
    {
        foreach (var want in wanted)
        {
            if (_matchCache.TryGetValue((proto, want.Id), out var cached))
            {
                if (cached)
                    return true;
                continue;
            }

            var result = proto == want.Id;
            if (!result)
            {
                foreach (var (parent, _) in _proto.EnumerateAllParents<EntityPrototype>(proto))
                {
                    if (parent != want.Id)
                        continue;

                    result = true;
                    break;
                }
            }

            _matchCache[(proto, want.Id)] = result;
            if (result)
                return true;
        }

        return false;
    }
}
