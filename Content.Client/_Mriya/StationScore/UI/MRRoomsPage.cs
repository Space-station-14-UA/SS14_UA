using System.Globalization;
using System.Text;
using Content.Shared._Mriya.StationScore;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. "Rooms" page: the rooms the score sees, with icons for light, dirt, fill, size, air and room type.
/// </summary>
public sealed class MRRoomsPage : MRStationScorePage
{
    // MR. Room icons: sprites of the game, tinted by state.
    private static readonly SpriteSpecifier PageIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Devices/station_beacon.rsi"), "icon");
    private static readonly SpriteSpecifier LightIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Power/light_bulb.rsi"), "normal");
    private static readonly SpriteSpecifier DirtIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Specific/Janitorial/trashbag.rsi"), "icon-3");
    private static readonly SpriteSpecifier FillIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Structures/Storage/Crates/generic.rsi"), "icon");
    private static readonly SpriteSpecifier SizeIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tiles/tile.rsi"), "dark");
    private static readonly SpriteSpecifier AirIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tanks/oxygen.rsi"), "icon");
    private static readonly SpriteSpecifier BeaconIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Devices/station_beacon.rsi"), "icon");
    private static readonly SpriteSpecifier EquipmentIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tools/wrench.rsi"), "icon");

    private readonly BoxContainer _rooms = VBox(2);

    /// <summary>
    /// MR. What the room list showed last time. The game can resend the same state every frame:
    /// rebuilding the list each time made it flicker, so it is rebuilt only when something changed.
    /// </summary>
    private string? _roomsShown;

    public MRRoomsPage() : base("mr-station-score-tab-rooms", PageIcon)
    {
        var section = Section(SectionColor, out var box);
        box.AddChild(Line(Loc.GetString("mr-station-score-rooms-header")));
        box.AddChild(_rooms);
        AddSection(section);
    }

    public override (string? Text, bool Urgent) Badge(MRStationScoreBoundUserInterfaceState state)
    {
        return (state.Rooms.Count > 0 ? state.Rooms.Count.ToString() : null, false);
    }

    public override void Update(MRStationScoreBoundUserInterfaceState state)
    {
        var rows = new List<Control>();
        var shownText = new StringBuilder();
        var shown = 0;
        foreach (var room in state.Rooms)
        {
            var typeWins = room.RoomType != null && room.TypeMultiplier >= room.CategoryMultiplier;
            var name = typeWins
                ? Loc.GetString(room.RoomType!)
                : room.CategoryRecognized && room.Category != null ? Loc.GetString(room.Category) : null;

            // MR. Tiny closets clutter the list; a named room or a beacon problem is always shown.
            if (name == null && room.BeaconProblem == null && room.Tiles < 4)
                continue;

            name ??= Loc.GetString("mr-station-score-room-unnamed", ("tiles", room.Tiles));
            shown++;

            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
            var markup = Loc.GetString("mr-station-score-room-row",
                ("name", FormattedMessage.EscapeText(name)),
                ("score", MRNumberFormat.Format(room.Score)),
                ("multiplier", room.Multiplier.ToString("0.##", CultureInfo.InvariantCulture)));
            var text = Line(markup);
            text.HorizontalExpand = true;
            text.VerticalAlignment = VAlignment.Center;
            row.AddChild(text);
            shownText.Append(markup).Append('|');

            foreach (var icon in RoomIcons(state, room, typeWins))
            {
                row.AddChild(icon);
                shownText.Append(icon.ToolTip).Append(icon.ModulateSelfOverride).Append('|');
            }

            shownText.Append('\n');

            var box = new StyleBoxFlat { BackgroundColor = TaskColor };
            box.SetContentMarginOverride(StyleBox.Margin.All, 3);
            var panel = new PanelContainer { PanelOverride = box };
            panel.AddChild(row);
            rows.Add(panel);
        }

        var signature = shownText.ToString();
        if (signature == _roomsShown)
            return;

        _roomsShown = signature;
        _rooms.RemoveAllChildren();
        _rooms.AddChild(Legend());
        foreach (var row in rows)
        {
            _rooms.AddChild(row);
        }

        if (shown == 0)
            _rooms.AddChild(Line(Loc.GetString("mr-station-score-rooms-none")));
    }

    /// <summary>
    /// MR. Legend above the room list: what each icon means.
    /// </summary>
    private Control Legend()
    {
        var box = VBox(2);
        box.AddChild(Line(Loc.GetString("mr-room-legend-header")));
        // MR. Three icons per line with plain labels: one long line of wrapping texts was wider than the page
        // and made the whole list jump every frame.
        var grid = new GridContainer { Columns = 6, HSeparationOverride = 6, VSeparationOverride = 2 };
        void Add(SpriteSpecifier icon, Color color, string text)
        {
            grid.AddChild(RoomIcon(icon, color, null));
            grid.AddChild(new Label { Text = Loc.GetString(text), MinWidth = 110, VAlign = Label.VAlignMode.Center });
        }

        Add(LightIcon, Color.White, "mr-room-legend-light");
        Add(DirtIcon, Warn, "mr-room-legend-dirt");
        Add(FillIcon, Good, "mr-room-legend-fill");
        Add(SizeIcon, Warn, "mr-room-legend-size");
        Add(AirIcon, Good, "mr-room-legend-air");
        Add(BeaconIcon, Color.White, "mr-room-legend-type");
        box.AddChild(grid);
        box.AddChild(Line(Loc.GetString("mr-room-legend-hint")));
        return box;
    }

    private TextureRect RoomIcon(SpriteSpecifier icon, Color color, string? tooltip)
    {
        var rect = Icon(Frame(icon), 1f, 32);
        rect.VerticalAlignment = VAlignment.Center;
        rect.ModulateSelfOverride = color;
        if (tooltip != null)
        {
            rect.ToolTip = tooltip;
            rect.MouseFilter = MouseFilterMode.Stop;
        }

        return rect;
    }

    /// <summary>
    /// MR. Icons of one room: light, dirt, fill, size, air and how its type was found. Numbers only in tooltips.
    /// </summary>
    private List<Control> RoomIcons(MRStationScoreBoundUserInterfaceState state, MRRoomScoreData room, bool typeWins)
    {
        var icons = new List<Control>();

        // MR. Light: very dark, dark, normal, bright.
        var bright = (int) MathF.Ceiling(room.LightsNeeded * state.BrightFactor);
        if (room.Lights == 0 && room.LightsNeeded > 0)
            icons.Add(RoomIcon(LightIcon, Bad, Loc.GetString("mr-room-icon-light-verydark",
                ("needed", room.LightsNeeded), ("percent", Percent(room.DarkPenalty)))));
        else if (room.DarkPenalty >= 0.01f)
            icons.Add(RoomIcon(LightIcon, Warn, Loc.GetString("mr-room-icon-light-dark",
                ("lights", room.Lights), ("needed", room.LightsNeeded), ("percent", Percent(room.DarkPenalty)))));
        else if (room.LightBonus > 0f)
            icons.Add(RoomIcon(LightIcon, Bright, Loc.GetString("mr-room-icon-light-bright",
                ("lights", room.Lights), ("percent", Percent(room.LightBonus)))));
        else
            icons.Add(RoomIcon(LightIcon, Color.White, Loc.GetString("mr-room-icon-light-normal",
                ("lights", room.Lights), ("needed", room.LightsNeeded), ("bright", bright), ("bonus", Percent(state.BrightBonus)))));

        // MR. Dirt: only when there is some.
        if (room.TrashCount > 0 || room.PuddleCount > 0)
            icons.Add(RoomIcon(DirtIcon, Warn, Loc.GetString("mr-room-icon-dirt",
                ("trash", room.TrashCount), ("trashPercent", Percent(room.TrashPenalty)),
                ("puddles", room.PuddleCount), ("puddlePercent", Percent(room.PuddlePenalty)))));

        // MR. Fill: empty, partly filled, filled.
        if (room.DecorThings == 0)
            icons.Add(RoomIcon(FillIcon, Grey, Loc.GetString("mr-room-icon-fill-empty",
                ("needed", room.DecorNeeded), ("max", Percent(state.MaxDecorBonus)))));
        else if (room.DecorThings < room.DecorNeeded)
            icons.Add(RoomIcon(FillIcon, Warn, Loc.GetString("mr-room-icon-fill-partial",
                ("things", room.DecorThings), ("needed", room.DecorNeeded),
                ("percent", Percent(room.DecorBonus)), ("max", Percent(state.MaxDecorBonus)))));
        else
            icons.Add(RoomIcon(FillIcon, Good, Loc.GetString("mr-room-icon-fill-full",
                ("percent", Percent(room.DecorBonus)))));

        // MR. Size: too big, or too small for a room type it has the equipment for.
        if (room.Oversize)
            icons.Add(RoomIcon(SizeIcon, Bad, Loc.GetString("mr-room-icon-size-big",
                ("tiles", room.Tiles), ("max", room.MaxTiles))));
        else if (!typeWins && room.TooSmallType is { } smallType)
            icons.Add(RoomIcon(SizeIcon, Warn, Loc.GetString("mr-room-icon-size-small",
                ("type", Loc.GetString(smallType)), ("tiles", room.Tiles), ("min", room.TooSmallMin))));

        // MR. Air.
        if (state.AirBonus > 0f)
        {
            icons.Add(room.AirBonus >= 0.01f
                ? RoomIcon(AirIcon, Good, Loc.GetString("mr-room-icon-air-good",
                    ("percent", Percent(room.AirBonus)), ("good", room.AirTiles), ("tiles", room.Tiles)))
                : RoomIcon(AirIcon, Bad, Loc.GetString("mr-room-icon-air-bad",
                    ("max", Percent(state.AirBonus)))));
        }

        // MR. How the type was found, or why the beacon did not work.
        if (room.BeaconProblem is { } problem)
            icons.Add(RoomIcon(BeaconIcon, Bad, FormattedMessage.RemoveMarkupPermissive(Loc.GetString(problem,
                ("text", room.BeaconText ?? string.Empty), ("min", room.BeaconMinTiles),
                ("missing", room.BeaconMissing ?? string.Empty)))));
        else if (typeWins && room.TypeSource == MRRoomTypeSource.Beacon)
            icons.Add(RoomIcon(BeaconIcon, Color.White, Loc.GetString("mr-room-icon-type-beacon",
                ("text", room.BeaconText ?? string.Empty))));
        else if (typeWins && room.TypeSource == MRRoomTypeSource.Equipment)
            icons.Add(RoomIcon(EquipmentIcon, Color.White, Loc.GetString("mr-room-icon-type-equipment")));

        return icons;
    }
}
