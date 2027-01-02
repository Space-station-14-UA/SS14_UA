using System.Numerics;
using Content.Shared._Mriya.StationScore;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. How a room is shown in the terminal and on the construction map: its name, its state icons and the
/// room names drawn on the map. Texts only, no controls: the pages lay them out their own way.
/// </summary>
public sealed class MRRoomViewSystem : EntitySystem
{
    // MR. Room icons: sprites of the game, tinted by state.
    public static readonly SpriteSpecifier LightIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Power/light_bulb.rsi"), "normal");
    public static readonly SpriteSpecifier DirtIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Specific/Janitorial/trashbag.rsi"), "icon-3");
    public static readonly SpriteSpecifier FillIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Structures/Storage/Crates/generic.rsi"), "icon");
    public static readonly SpriteSpecifier SizeIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tiles/tile.rsi"), "dark");
    public static readonly SpriteSpecifier AirIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tanks/oxygen.rsi"), "icon");
    public static readonly SpriteSpecifier BeaconIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Devices/station_beacon.rsi"), "icon");
    public static readonly SpriteSpecifier EquipmentIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tools/wrench.rsi"), "icon");
    public static readonly SpriteSpecifier CorridorIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Structures/Furniture/potted_plants.rsi"), "plant-01");

    /// <summary>
    /// MR. The room type is what names the room: it is there and beats the content category.
    /// </summary>
    public bool TypeWins(MRRoomScoreData room)
    {
        return room.RoomType != null && room.TypeMultiplier >= room.CategoryMultiplier;
    }

    /// <summary>
    /// MR. Name of the room (author's rules): its type; with a beacon that gives no bonus, the beacon's name
    /// (its icon is red); a corridor; its content category; otherwise "room of N tiles". Null for a tiny
    /// closet with nothing in it.
    /// </summary>
    public string? Name(MRRoomScoreData room)
    {
        if (TypeWins(room))
            return Loc.GetString(room.RoomType!);

        if (room.BeaconProblem != null && !string.IsNullOrEmpty(room.BeaconText))
            return room.BeaconText;

        if (room.Corridor)
            return Loc.GetString("mr-station-score-room-corridor");

        if (room.CategoryRecognized && room.Category != null)
            return Loc.GetString(room.Category);

        return room.Tiles < 4 ? null : Loc.GetString("mr-station-score-room-unnamed", ("tiles", room.Tiles));
    }

    /// <summary>
    /// MR. Icons of one room: light, dirt, fill, size, air and how its type was found. Numbers only in tooltips.
    /// </summary>
    public List<MRRoomIcon> Icons(MRStationScoreBoundUserInterfaceState state, MRRoomScoreData room)
    {
        var icons = new List<MRRoomIcon>();
        var typeWins = TypeWins(room);

        // MR. Light: very dark, dark, normal, bright.
        var bright = (int) MathF.Ceiling(room.LightsNeeded * state.BrightFactor);
        if (room.Lights == 0 && room.LightsNeeded > 0)
            icons.Add(new MRRoomIcon(LightIcon, Bad, Loc.GetString("mr-room-icon-light-verydark",
                ("needed", room.LightsNeeded), ("percent", Percent(room.DarkPenalty)))));
        else if (room.DarkPenalty >= 0.01f)
            icons.Add(new MRRoomIcon(LightIcon, Warn, Loc.GetString("mr-room-icon-light-dark",
                ("lights", room.Lights), ("needed", room.LightsNeeded), ("percent", Percent(room.DarkPenalty)))));
        else if (room.LightBonus > 0f)
            icons.Add(new MRRoomIcon(LightIcon, Bright, Loc.GetString("mr-room-icon-light-bright",
                ("lights", room.Lights), ("percent", Percent(room.LightBonus)))));
        else
            icons.Add(new MRRoomIcon(LightIcon, Color.White, Loc.GetString("mr-room-icon-light-normal",
                ("lights", room.Lights), ("needed", room.LightsNeeded), ("bright", bright), ("bonus", Percent(state.BrightBonus)))));

        // MR. Dirt: only when there is some.
        if (room.TrashCount > 0 || room.PuddleCount > 0)
            icons.Add(new MRRoomIcon(DirtIcon, Warn, Loc.GetString("mr-room-icon-dirt",
                ("trash", room.TrashCount), ("trashPercent", Percent(room.TrashPenalty)),
                ("puddles", room.PuddleCount), ("puddlePercent", Percent(room.PuddlePenalty)))));

        // MR. Fill: empty, partly filled, filled.
        if (room.DecorThings == 0)
            icons.Add(new MRRoomIcon(FillIcon, Grey, Loc.GetString("mr-room-icon-fill-empty",
                ("needed", room.DecorNeeded), ("max", Percent(state.MaxDecorBonus)))));
        else if (room.DecorThings < room.DecorNeeded)
            icons.Add(new MRRoomIcon(FillIcon, Warn, Loc.GetString("mr-room-icon-fill-partial",
                ("things", room.DecorThings), ("needed", room.DecorNeeded),
                ("percent", Percent(room.DecorBonus)), ("max", Percent(state.MaxDecorBonus)))));
        else
            icons.Add(new MRRoomIcon(FillIcon, Good, Loc.GetString("mr-room-icon-fill-full",
                ("percent", Percent(room.DecorBonus)))));

        // MR. Size: too big, or too small for a room type it has the equipment for.
        if (room.Oversize)
            icons.Add(new MRRoomIcon(SizeIcon, Bad, Loc.GetString("mr-room-icon-size-big",
                ("tiles", room.Tiles), ("max", room.MaxTiles))));
        else if (!typeWins && room.TooSmallType is { } smallType)
            icons.Add(new MRRoomIcon(SizeIcon, Warn, Loc.GetString("mr-room-icon-size-small",
                ("type", Loc.GetString(smallType)), ("tiles", room.Tiles), ("min", room.TooSmallMin))));

        // MR. Air.
        if (state.AirBonus > 0f)
        {
            icons.Add(room.AirBonus >= 0.01f
                ? new MRRoomIcon(AirIcon, Good, Loc.GetString("mr-room-icon-air-good",
                    ("percent", Percent(room.AirBonus)), ("good", room.AirTiles), ("tiles", room.Tiles)))
                : new MRRoomIcon(AirIcon, Bad, Loc.GetString("mr-room-icon-air-bad",
                    ("max", Percent(state.AirBonus)))));
        }

        // MR. Corridor: its things and their bonus.
        if (room.Corridor)
            icons.Add(new MRRoomIcon(CorridorIcon, room.CorridorItems > 0 ? Good : Grey, Loc.GetString("mr-room-icon-corridor",
                ("items", room.CorridorItems), ("percent", Percent(room.CorridorBonus)),
                ("max", Percent(state.MaxCorridorBonus)), ("doors", room.Doors))));

        // MR. How the type was found, or why the beacon did not work.
        if (room.BeaconProblem is { } problem)
            icons.Add(new MRRoomIcon(BeaconIcon, Bad, FormattedMessage.RemoveMarkupPermissive(Loc.GetString(problem,
                ("text", room.BeaconText ?? string.Empty), ("min", room.BeaconMinTiles),
                ("missing", room.BeaconMissing ?? string.Empty)))));
        else if (typeWins && room.TypeSource == MRRoomTypeSource.Beacon)
            icons.Add(new MRRoomIcon(BeaconIcon, Color.White, Loc.GetString("mr-room-icon-type-beacon",
                ("text", room.BeaconText ?? string.Empty))));
        else if (typeWins && room.TypeSource == MRRoomTypeSource.Equipment)
            icons.Add(new MRRoomIcon(EquipmentIcon, Color.White, Loc.GetString("mr-room-icon-type-equipment")));

        return icons;
    }

    // MR. Label colours: a room type in gold like the outline, a corridor in a cool grey-blue, content in white.
    private static readonly Color TypeLabel = Color.FromHex("#FFD479");
    private static readonly Color CorridorLabel = Color.FromHex("#9DB7CF");
    private static readonly Color ContentLabel = Color.FromHex("#E6E6E6");

    /// <summary>
    /// MR. Names the score gave to rooms without a beacon: their type, "corridor" or their content.
    /// Rooms with a beacon already have the beacon's label; plain rooms get none.
    /// </summary>
    public List<(Vector2i, string, Color)> RoomLabels(MRConstructionMapBoundUserInterfaceState state)
    {
        var labels = new List<(Vector2i, string, Color)>();
        foreach (var map in state.Rooms)
        {
            var room = map.Room;
            if (room.BeaconText != null || room.TypeSource == MRRoomTypeSource.Beacon || map.Tiles.Count == 0)
                continue;

            Color color;
            if (TypeWins(room))
                color = TypeLabel;
            else if (room.Corridor)
                color = CorridorLabel;
            else if (room.CategoryRecognized && room.Category != null)
                color = ContentLabel;
            else
                continue;

            if (Name(room) is { } name)
                labels.Add((Middle(map.Tiles), name, color));
        }

        return labels;
    }

    /// <summary>
    /// MR. The room's tile nearest to its centre, so the label is inside even in an L-shaped room.
    /// </summary>
    private static Vector2i Middle(List<Vector2i> tiles)
    {
        var centre = Vector2.Zero;
        foreach (var tile in tiles)
        {
            centre += tile;
        }

        centre /= tiles.Count;
        var best = tiles[0];
        var bestDistance = float.MaxValue;
        foreach (var tile in tiles)
        {
            var distance = (tile - centre).LengthSquared();
            if (distance >= bestDistance)
                continue;

            best = tile;
            bestDistance = distance;
        }

        return best;
    }
}
