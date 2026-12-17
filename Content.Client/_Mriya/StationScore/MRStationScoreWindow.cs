using System.Linq;
using System.Numerics;
using System.Text;
using Content.Client.UserInterface.Controls;
using Content.Shared._Mriya.StationScore;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Window of the station score terminal: current score, next milestone and hints.
/// </summary>
public sealed class MRStationScoreWindow : FancyWindow
{
    [Dependency] private IPrototypeManager _proto = default!;

    public event Action? RefreshPressed;
    public event Action<string>? DirectionChosen;

    private readonly RichTextLabel _summary;
    private readonly RichTextLabel _rooms;
    private readonly BoxContainer _directions;

    public MRStationScoreWindow()
    {
        IoCManager.InjectDependencies(this);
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
        _directions = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            Visible = false,
        };

        var content = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(8),
            SeparationOverride = 8,
        };
        content.AddChild(_summary);
        content.AddChild(_directions);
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
            _directions.Visible = false;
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

        summary.AppendLine(Loc.GetString("mr-station-score-milestones",
            ("reached", state.ReachedMilestones),
            ("total", state.TotalMilestones)));

        summary.AppendLine(state.DirectionPath.Count > 0
            ? Loc.GetString("mr-station-score-direction",
                ("direction", string.Join(" → ", state.DirectionPath.Select(d => Loc.GetString(d)))))
            : Loc.GetString("mr-station-score-no-direction"));

        if (state.Tasks.Count > 0)
        {
            summary.AppendLine(Loc.GetString("mr-station-score-tasks-header"));
            foreach (var task in state.Tasks)
            {
                summary.AppendLine(Loc.GetString(task.Built ? "mr-station-score-task-built" : "mr-station-score-task",
                    ("room", Loc.GetString(task.RoomType)),
                    ("multiplier", MathF.Round(task.Multiplier, 2))));
            }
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
        UpdateDirections(state);

        var rooms = new StringBuilder();
        rooms.AppendLine(Loc.GetString("mr-station-score-rooms-header", ("count", state.Rooms.Count)));

        foreach (var room in state.Rooms)
        {
            // MR. The strict room type is shown when it gives at least as much as the category.
            var typeWins = room.RoomType != null && room.TypeMultiplier >= room.CategoryMultiplier;
            var name = typeWins
                ? Loc.GetString(room.RoomType!)
                : room.CategoryRecognized && room.Category != null
                    ? Loc.GetString(room.Category)
                    : Loc.GetString("mr-station-score-room-plain");

            rooms.AppendLine(Loc.GetString("mr-station-score-room",
                ("name", name),
                ("tiles", room.Tiles),
                ("score", MathF.Round(room.Score)),
                ("multiplier", MathF.Round(room.Multiplier, 2))));

            AppendCategory(rooms, state, room, typeWins);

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

    /// <summary>
    /// MR. Why the room is (or is not) recognized as a category, and its neighbour bonus.
    /// </summary>
    private void AppendCategory(StringBuilder rooms, MRStationScoreBoundUserInterfaceState state, MRRoomScoreData room, bool typeWins)
    {
        if (room.Category == null)
            return;

        var category = Loc.GetString(room.Category);
        if (room.CategoryRecognized)
        {
            rooms.AppendLine(Loc.GetString("mr-station-score-category-recognized",
                ("category", category),
                ("completeness", Percent(room.Completeness)),
                ("minCompleteness", Percent(state.MinCompleteness)),
                ("purity", Percent(room.Purity)),
                ("minPurity", Percent(state.MinPurity)),
                ("base", MathF.Round(room.CategoryBase, 2)),
                ("c", MathF.Round(room.Completeness, 2)),
                ("p", MathF.Round(room.Purity, 2)),
                ("multiplier", MathF.Round(room.CategoryMultiplier, 2))));

            if (typeWins)
            {
                rooms.AppendLine(Loc.GetString("mr-station-score-category-type-wins",
                    ("type", Loc.GetString(room.RoomType!)),
                    ("multiplier", MathF.Round(room.TypeMultiplier, 2))));
            }
        }
        else
        {
            var reasons = new List<string>();
            if (room.Tiles < state.CategoryMinTiles)
                reasons.Add(Loc.GetString("mr-station-score-category-too-small", ("tiles", room.Tiles), ("min", state.CategoryMinTiles)));
            if (room.Completeness < state.MinCompleteness)
                reasons.Add(Loc.GetString("mr-station-score-category-low-completeness",
                    ("value", Percent(room.Completeness)), ("min", Percent(state.MinCompleteness))));
            if (room.Purity < state.MinPurity)
                reasons.Add(Loc.GetString("mr-station-score-category-low-purity",
                    ("value", Percent(room.Purity)), ("min", Percent(state.MinPurity))));

            rooms.AppendLine(Loc.GetString("mr-station-score-category-rejected",
                ("category", category),
                ("reasons", string.Join("; ", reasons))));
        }

        var present = room.CategoryItems
            .Where(i => i.Found > 0)
            .Select(i => Loc.GetString("mr-station-score-category-item",
                ("name", ItemName(i.Prototype)), ("found", Math.Min(i.Found, i.Cap)), ("cap", i.Cap)))
            .ToList();
        if (present.Count > 0)
            rooms.AppendLine(Loc.GetString("mr-station-score-category-present", ("items", string.Join(", ", present))));

        // MR. The heaviest missing items first: they add the most completeness.
        var missing = room.CategoryItems
            .Where(i => i.Found < i.Cap)
            .OrderByDescending(i => i.Weight * (i.Cap - i.Found) / i.Cap)
            .Take(4)
            .Select(i => Loc.GetString(i.Unpowered > 0 ? "mr-station-score-category-item-unpowered" : "mr-station-score-category-item",
                ("name", ItemName(i.Prototype)), ("found", i.Found), ("cap", i.Cap), ("unpowered", i.Unpowered)))
            .ToList();
        if (missing.Count > 0)
            rooms.AppendLine(Loc.GetString("mr-station-score-category-missing", ("items", string.Join(", ", missing))));

        if (room.OtherCategories.Count > 0)
        {
            var others = room.OtherCategories
                .Take(3)
                .Select(o => Loc.GetString("mr-station-score-category-share",
                    ("category", Loc.GetString(o.Category)), ("share", Percent(o.Share))));
            rooms.AppendLine(Loc.GetString("mr-station-score-category-others", ("items", string.Join(", ", others))));
        }

        foreach (var neighbour in room.Neighbours)
        {
            var key = neighbour.Status switch
            {
                MRNeighbourStatus.LowCompleteness => "mr-station-score-neighbour-low-completeness",
                MRNeighbourStatus.NoPower => "mr-station-score-neighbour-no-power",
                _ => "mr-station-score-neighbour-bonus",
            };
            rooms.AppendLine(Loc.GetString(key,
                ("category", Loc.GetString(neighbour.Category)),
                ("bonus", Percent(neighbour.Bonus)),
                ("min", Percent(state.AdjacencyMinCompleteness))));
        }

        if (room.AdjacencyBonus > 0)
        {
            var raw = room.Neighbours.Where(n => n.Status == MRNeighbourStatus.Bonus).Sum(n => n.Bonus);
            rooms.AppendLine(Loc.GetString(raw > room.AdjacencyBonus + 0.001f
                    ? "mr-station-score-neighbour-total-capped"
                    : "mr-station-score-neighbour-total",
                ("bonus", Percent(room.AdjacencyBonus))));
        }
    }

    private static int Percent(float value)
    {
        return (int) MathF.Round(value * 100f);
    }

    private string ItemName(string prototype)
    {
        return _proto.TryIndex<EntityPrototype>(prototype, out var proto) ? proto.Name : prototype;
    }

    private void UpdateDirections(MRStationScoreBoundUserInterfaceState state)
    {
        _directions.RemoveAllChildren();
        _directions.Visible = state.DirectionChoices.Count > 0;
        if (!_directions.Visible)
            return;

        var header = new RichTextLabel();
        header.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-choose-header")));
        _directions.AddChild(header);

        foreach (var choice in state.DirectionChoices)
        {
            var button = new Button
            {
                Text = Loc.GetString(choice.Name),
                ToolTip = Loc.GetString(choice.Description),
            };
            var id = choice.Id;
            button.OnPressed += _ => DirectionChosen?.Invoke(id);
            _directions.AddChild(button);

            var description = new Label
            {
                Text = Loc.GetString(choice.Description),
                FontColorOverride = Color.Gray,
                Margin = new Thickness(8, 0, 0, 4),
            };
            _directions.AddChild(description);
        }
    }
}
