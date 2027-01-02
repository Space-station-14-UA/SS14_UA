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
    private static readonly SpriteSpecifier PageIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Devices/station_beacon.rsi"), "icon");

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
        var view = EntMan.System<MRRoomViewSystem>();
        foreach (var room in state.Rooms)
        {
            // MR. Tiny closets clutter the list; a named room or a beacon problem is always shown.
            var name = view.Name(room);
            if (name == null)
                continue;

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

            foreach (var icon in view.Icons(state, room))
            {
                row.AddChild(RoomIcon(icon.Icon, icon.Color, icon.Text));
                shownText.Append(icon.Text).Append(icon.Color).Append('|');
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

        Add(MRRoomViewSystem.LightIcon, Color.White, "mr-room-legend-light");
        Add(MRRoomViewSystem.DirtIcon, Warn, "mr-room-legend-dirt");
        Add(MRRoomViewSystem.FillIcon, Good, "mr-room-legend-fill");
        Add(MRRoomViewSystem.SizeIcon, Warn, "mr-room-legend-size");
        Add(MRRoomViewSystem.AirIcon, Good, "mr-room-legend-air");
        Add(MRRoomViewSystem.BeaconIcon, Color.White, "mr-room-legend-type");
        Add(MRRoomViewSystem.CorridorIcon, Good, "mr-room-legend-corridor");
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
}
