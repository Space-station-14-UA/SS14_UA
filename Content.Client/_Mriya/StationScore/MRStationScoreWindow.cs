using System.Numerics;
using System.Text;
using Content.Client.UserInterface.Controls;
using Content.Shared._Mriya.StationScore;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Window of the station score terminal: current score, next milestone and hints.
/// </summary>
public sealed class MRStationScoreWindow : FancyWindow
{
    public event Action? RefreshPressed;

    private readonly RichTextLabel _summary;
    private readonly RichTextLabel _rooms;

    public MRStationScoreWindow()
    {
        Title = Loc.GetString("mr-station-score-window-title");
        MinSize = new Vector2(460, 420);

        var refresh = new Button
        {
            Text = Loc.GetString("mr-station-score-refresh"),
            HorizontalAlignment = HAlignment.Right,
        };
        refresh.OnPressed += _ => RefreshPressed?.Invoke();

        _summary = new RichTextLabel();
        _rooms = new RichTextLabel();

        var content = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(8),
            SeparationOverride = 8,
        };
        content.AddChild(_summary);
        content.AddChild(_rooms);

        var scroll = new ScrollContainer
        {
            VerticalExpand = true,
            HScrollEnabled = false,
        };
        scroll.AddChild(content);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
        };
        root.AddChild(scroll);
        root.AddChild(refresh);

        ContentsContainer.AddChild(root);
    }

    public void UpdateState(MRStationScoreBoundUserInterfaceState state)
    {
        if (!state.HasStation)
        {
            _summary.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-no-station")));
            _rooms.SetMessage(string.Empty);
            return;
        }

        var summary = new StringBuilder();
        summary.AppendLine(Loc.GetString("mr-station-score-current", ("score", MathF.Round(state.Score))));

        if (state.NextMilestone is { } next)
        {
            summary.AppendLine(Loc.GetString("mr-station-score-next-milestone",
                ("milestone", MathF.Round(next)),
                ("remaining", MathF.Ceiling(next - state.Score))));
        }
        else
        {
            summary.AppendLine(Loc.GetString("mr-station-score-all-milestones"));
        }

        summary.AppendLine(Loc.GetString("mr-station-score-tiles",
            ("total", state.TileCount),
            ("enclosed", state.EnclosedTileCount)));

        var open = state.TileCount - state.EnclosedTileCount;
        if (open > 0)
        {
            summary.AppendLine(Loc.GetString("mr-station-score-hint-enclose",
                ("count", open),
                ("multiplier", state.EnclosedMultiplier)));
        }

        _summary.SetMessage(FormattedMessage.FromMarkupOrThrow(summary.ToString().TrimEnd()));

        var rooms = new StringBuilder();
        rooms.AppendLine(Loc.GetString("mr-station-score-rooms-header", ("count", state.Rooms.Count)));

        foreach (var room in state.Rooms)
        {
            var name = room.RoomType != null
                ? Loc.GetString(room.RoomType)
                : Loc.GetString("mr-station-score-room-plain");

            rooms.AppendLine(Loc.GetString("mr-station-score-room",
                ("name", name),
                ("tiles", room.Tiles),
                ("score", MathF.Round(room.Score)),
                ("multiplier", room.Multiplier)));

            if (room.ClosestRoomType == null)
                continue;

            rooms.AppendLine(Loc.GetString("mr-station-score-room-almost",
                ("type", Loc.GetString(room.ClosestRoomType))));

            foreach (var missing in room.Missing)
            {
                rooms.AppendLine(Loc.GetString("mr-station-score-room-missing",
                    ("name", Loc.GetString(missing.Name)),
                    ("needed", missing.Needed),
                    ("found", missing.Found - missing.Unpowered),
                    ("unpowered", missing.Unpowered)));
            }
        }

        _rooms.SetMessage(FormattedMessage.FromMarkupOrThrow(rooms.ToString().TrimEnd()));
    }
}
