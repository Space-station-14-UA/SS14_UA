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
/// MR. Room upkeep: fill, trash, puddles, light and air.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    /// <summary>
    /// MR. Fill bonus (varied things per tile) and penalties for trash, puddles and too little light.
    /// </summary>
    private void EvaluateUpkeep(GridData grid, Region region, MRStationScoreConfigPrototype config)
    {
        var room = region.Data;
        var tiles = region.Tiles.Count;
        var trash = 0;
        var puddles = 0;
        var decor = new Dictionary<string, int>();

        foreach (var uid in region.Entities)
        {
            if (HasComp<PuddleComponent>(uid))
            {
                puddles++;
                continue;
            }

            if (_whitelist.IsWhitelistPass(config.TrashWhitelist, uid))
            {
                trash++;
                continue;
            }

            if (!_whitelist.IsWhitelistPass(config.DecorWhitelist, uid)
                || MetaData(uid).EntityPrototype?.ID is not { } proto)
                continue;

            decor[proto] = decor.GetValueOrDefault(proto) + 1;
        }

        var things = decor.Values.Sum(n => Math.Min(n, config.DecorPerPrototype));
        room.DecorThings = things;
        room.DecorNeeded = (int) MathF.Ceiling(tiles * config.DecorFullDensity);
        if (config.DecorFullDensity > 0)
            room.DecorBonus = config.MaxDecorBonus * MathF.Min(1f, things / (float) tiles / config.DecorFullDensity);

        room.TrashCount = trash;
        room.PuddleCount = puddles;
        room.TrashPenalty = MathF.Min(config.MaxTrashPenalty, trash * config.TrashPenalty);
        room.PuddlePenalty = MathF.Min(config.MaxPuddlePenalty, puddles * config.PuddlePenalty);

        EvaluateAir(grid, region, config);

        room.Lights = CountLights(grid, region);
        room.LightBonus = 0f;
        room.MaxTiles = config.MaxRoomTiles;
        room.Oversize = tiles > config.MaxRoomTiles;
        if (config.TilesPerLight > 0)
        {
            var needed = (int) MathF.Ceiling(tiles / (float) config.TilesPerLight);
            room.LightsNeeded = needed;
            room.DarkPenalty = config.MaxDarkPenalty * (1f - MathF.Min(1f, room.Lights / (float) needed));

            // MR. A bright room: plenty of lamps give a small bonus.
            if (room.Lights >= needed * config.BrightFactor)
                room.LightBonus = config.BrightBonus;
        }
    }

    /// <summary>
    /// MR. Breathable air (DESIGN.md 4, stage 2): the share of tiles with good air gives the room its bonus.
    /// </summary>
    private void EvaluateAir(GridData grid, Region region, MRStationScoreConfigPrototype config)
    {
        var room = region.Data;
        room.AirTiles = 0;
        room.AirBonus = 0f;
        if (config.AirBonus <= 0f || region.Tiles.Count == 0)
            return;

        foreach (var pos in region.Tiles)
        {
            if (IsBreathable(_atmos.GetTileMixture(grid.Grid.Owner, null, pos), config))
                room.AirTiles++;
        }

        room.AirBonus = config.AirBonus * room.AirTiles / region.Tiles.Count;
    }

    public static bool IsBreathable(GasMixture? air, MRStationScoreConfigPrototype config)
    {
        if (air == null)
            return false;

        var pressure = air.Pressure;
        var moles = air.TotalMoles;
        if (moles <= 0f
            || pressure < config.AirMinPressure
            || pressure > config.AirMaxPressure
            || air.Temperature < config.AirMinTemperature
            || air.Temperature > config.AirMaxTemperature)
            return false;

        if (air.GetMoles(Gas.Oxygen) / moles * pressure < config.AirMinOxygen)
            return false;

        foreach (var (gas, max) in config.AirMaxGases)
        {
            if (air.GetMoles(gas) / moles * pressure > max)
                return false;
        }

        return true;
    }

    /// <summary>
    /// MR. Lamps on a tile that light the room: all of them on its floor, on its walls only those facing into it.
    /// A lamp on a wall between two rooms counts for the room it shines into, not for the other one.
    /// </summary>
    private static void AddLights(GridData grid, Vector2i pos, Region region, HashSet<EntityUid> lit)
    {
        if (!grid.Lights.TryGetValue(pos, out var list))
            return;

        foreach (var uid in list)
        {
            if (region.Contains(pos)
                || !grid.LightFacing.TryGetValue(uid, out var facing)
                || region.Contains(facing))
                lit.Add(uid);
        }
    }
}
