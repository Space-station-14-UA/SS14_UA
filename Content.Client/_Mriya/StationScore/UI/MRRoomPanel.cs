using System.Globalization;
using System.Numerics;
using Content.Shared._Mriya.StationScore;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. Panel of the construction map: the room you stand in, its price, its state icons one under another
/// with their meaning, and the equipment of its room type (what is there and what is needed).
/// </summary>
public sealed class MRRoomPanel : BoxContainer
{
    [Dependency] private IEntityManager _entMan = default!;

    public MRRoomPanel()
    {
        IoCManager.InjectDependencies(this);
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 6;
    }

    public void ShowMessage(string markup)
    {
        RemoveAllChildren();
        AddChild(Line(markup));
        AddChild(Line(Loc.GetString("mr-construction-map-click-hint")));
    }

    public void ShowRoom(MRStationScoreBoundUserInterfaceState settings, MRRoomScoreData room)
    {
        RemoveAllChildren();

        var view = _entMan.System<MRRoomViewSystem>();
        var name = view.Name(room) ?? Loc.GetString("mr-station-score-room-unnamed", ("tiles", room.Tiles));
        AddChild(Line(Loc.GetString("mr-construction-map-name", ("name", FormattedMessage.EscapeText(name)))));
        AddChild(Line(Loc.GetString("mr-construction-map-price",
            ("score", MRNumberFormat.Format(room.Score)),
            ("multiplier", room.Multiplier.ToString("0.##", CultureInfo.InvariantCulture)),
            ("tiles", room.Tiles))));

        // MR. State icons one under another, each with its meaning in words.
        var state = Section(SectionColor, out var stateBox);
        stateBox.AddChild(Line(Loc.GetString("mr-construction-map-state")));
        var sprites = _entMan.System<SpriteSystem>();
        foreach (var icon in view.Icons(settings, room))
        {
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
            var rect = Icon(sprites.Frame0(icon.Icon), 1f, 32);
            rect.ModulateSelfOverride = icon.Color;
            rect.VerticalAlignment = VAlignment.Center;
            row.AddChild(rect);
            var text = Line(FormattedMessage.EscapeText(icon.Text));
            text.HorizontalExpand = true;
            text.VerticalAlignment = VAlignment.Center;
            row.AddChild(text);
            stateBox.AddChild(row);
        }

        AddChild(state);

        // MR. Equipment of the room type: have and need.
        var equipment = Section(SectionColor, out var equipmentBox);
        if (room.EquipmentFor is { } type && room.Equipment.Count > 0)
        {
            equipmentBox.AddChild(Line(Loc.GetString("mr-construction-map-equipment",
                ("type", FormattedMessage.EscapeText(Loc.GetString(type))))));
            foreach (var item in room.Equipment)
            {
                var key = item.Found >= item.Needed
                    ? "mr-construction-map-item-have"
                    : item.Unpowered > 0 ? "mr-construction-map-item-unpowered" : "mr-construction-map-item-missing";
                equipmentBox.AddChild(Line(Loc.GetString(key,
                    ("name", FormattedMessage.EscapeText(Loc.GetString(item.Name))),
                    ("found", item.Found),
                    ("needed", item.Needed),
                    ("unpowered", item.Unpowered))));
            }
        }
        else if (room.EquipmentFor is { } beaconOnly && room.TypeSource == MRRoomTypeSource.Beacon)
        {
            // MR. A type given by a beacon alone: nothing to build for its bonus.
            equipmentBox.AddChild(Line(Loc.GetString("mr-construction-map-beacon-only",
                ("type", FormattedMessage.EscapeText(Loc.GetString(beaconOnly))))));
        }
        else
        {
            equipmentBox.AddChild(Line(Loc.GetString("mr-construction-map-no-equipment")));
        }

        AddChild(equipment);
        AddChild(Line(Loc.GetString("mr-construction-map-click-hint")));
    }
}
