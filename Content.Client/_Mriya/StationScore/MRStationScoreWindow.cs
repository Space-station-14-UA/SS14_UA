using System.Linq;
using System.Numerics;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared._Mriya.StationScore;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Window of the construction terminal. Three tabs on the left:
/// 1) current: choices as cards on a blueprint, waiting reward, score and current tasks;
/// 2) next stage: what the next milestone brings;
/// 3) history of choices and the rooms the score sees and names.
/// </summary>
public sealed partial class MRStationScoreWindow : FancyWindow
{
    [Dependency] private IEntityManager _entMan = default!;

    public event Action? RefreshPressed;
    public event Action<string>? DirectionChosen;
    public event Action? RewardClaimed;
    public event Action<string>? OptionPicked;

    // MR. Colours of the window.
    private static readonly Color SectionColor = Color.FromHex("#1B1F2A");
    private static readonly Color RewardColor = Color.FromHex("#2E2A16");
    private static readonly Color CardColor = Color.FromHex("#0B1A33CC");
    private static readonly Color Gold = Color.FromHex("#E8C547");
    private static readonly Color BarBack = Color.FromHex("#0F0F14");
    private static readonly Color BarFill = Color.FromHex("#4CAF50");

    private readonly Control[] _pages;
    private readonly Button[] _tabs;

    // MR. Tab 1: current.
    private readonly BoxContainer _board;
    private readonly PanelContainer _rewardSection;
    private readonly RichTextLabel _rewardText = new();
    private readonly RichTextLabel _score = new();
    private readonly ProgressBar _progress;
    private readonly RichTextLabel _progressText = new();
    private readonly RichTextLabel _path = new();
    private readonly BoxContainer _tasks;

    // MR. Tab 2: next stage.
    private readonly BoxContainer _next;

    // MR. Tab 3: history and rooms.
    private readonly BoxContainer _history;
    private readonly BoxContainer _rooms;

    public MRStationScoreWindow()
    {
        IoCManager.InjectDependencies(this);

        Title = Loc.GetString("mr-station-score-window-title");
        MinSize = new Vector2(760, 600);
        SetSize = new Vector2(820, 700);

        // MR. Tab 1. The choice board is the only part on the blueprint background.
        _board = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(10),
            SeparationOverride = 8,
        };
        var blueprint = new MRBlueprintBackground { MinHeight = 190 };
        blueprint.AddChild(_board);

        var claim = new Button
        {
            Text = Loc.GetString("mr-station-score-claim"),
            StyleClasses = { StyleClass.Positive },
        };
        claim.OnPressed += _ => RewardClaimed?.Invoke();
        _rewardSection = Section(RewardColor, out var rewardBox, Gold);
        var rewardRow = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        _rewardText.HorizontalExpand = true;
        _rewardText.VerticalAlignment = VAlignment.Center;
        rewardRow.AddChild(_rewardText);
        rewardRow.AddChild(claim);
        rewardBox.AddChild(rewardRow);

        _progress = new ProgressBar
        {
            MinHeight = 14,
            Margin = new Thickness(0, 4),
            BackgroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = BarBack },
            ForegroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = BarFill },
        };
        var header = Section(SectionColor, out var headerBox);
        headerBox.AddChild(_score);
        headerBox.AddChild(_progress);
        headerBox.AddChild(_progressText);
        headerBox.AddChild(_path);

        var taskSection = Section(SectionColor, out var taskBox);
        taskBox.AddChild(Line(Loc.GetString("mr-station-score-tasks-header")));
        _tasks = VBox(2);
        taskBox.AddChild(_tasks);

        var current = Page(blueprint, _rewardSection, header, taskSection);

        // MR. Tab 2.
        _next = VBox(8);
        var next = Page(_next);

        // MR. Tab 3.
        var historySection = Section(SectionColor, out var historyBox);
        historyBox.AddChild(Line(Loc.GetString("mr-station-score-history-header")));
        _history = VBox(6);
        historyBox.AddChild(_history);

        var roomSection = Section(SectionColor, out var roomBox);
        roomBox.AddChild(Line(Loc.GetString("mr-station-score-rooms-header")));
        _rooms = VBox(2);
        roomBox.AddChild(_rooms);

        var history = Page(historySection, roomSection);

        _pages = [current, next, history];

        // MR. Tabs on the left, the refresh button under them.
        var tabColumn = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            MinWidth = 160,
            Margin = new Thickness(8, 8, 0, 8),
            SeparationOverride = 4,
        };

        var group = new ButtonGroup();
        string[] names = ["mr-station-score-tab-current", "mr-station-score-tab-next", "mr-station-score-tab-history"];
        _tabs = new Button[names.Length];
        for (var i = 0; i < names.Length; i++)
        {
            var index = i;
            var tab = new Button
            {
                Text = Loc.GetString(names[i]),
                ToggleMode = true,
                Group = group,
                MinHeight = 40,
                StyleClasses = { StyleClass.ButtonOpenRight },
            };
            tab.OnPressed += _ => ShowPage(index);
            _tabs[i] = tab;
            tabColumn.AddChild(tab);
        }

        tabColumn.AddChild(new Control { VerticalExpand = true });
        var refresh = new Button { Text = Loc.GetString("mr-station-score-refresh") };
        refresh.OnPressed += _ => RefreshPressed?.Invoke();
        tabColumn.AddChild(refresh);

        var pages = new PanelContainer { HorizontalExpand = true, VerticalExpand = true };
        foreach (var page in _pages)
        {
            pages.AddChild(page);
        }

        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        root.AddChild(tabColumn);
        root.AddChild(pages);
        ContentsContainer.AddChild(root);

        ShowPage(0);
    }

    private void ShowPage(int index)
    {
        for (var i = 0; i < _pages.Length; i++)
        {
            _pages[i].Visible = i == index;
            _tabs[i].Pressed = i == index;
        }
    }

    public void UpdateState(MRStationScoreBoundUserInterfaceState state)
    {
        if (!state.HasStation)
        {
            _board.RemoveAllChildren();
            _board.AddChild(Line(Loc.GetString("mr-station-score-no-station")));
            _rewardSection.Visible = false;
            return;
        }

        UpdateBoard(state);
        UpdateReward(state);
        UpdateHeader(state);
        UpdateTasks(state);
        UpdateNext(state);
        UpdateHistory(state);
        UpdateRooms(state);
    }

    #region Tab 1: current

    private void UpdateBoard(MRStationScoreBoundUserInterfaceState state)
    {
        _board.RemoveAllChildren();

        if (state.DirectionChoices.Count > 0)
        {
            _board.AddChild(Line(Loc.GetString("mr-station-score-choose-header")));
            _board.AddChild(Cards(state.DirectionChoices, id => DirectionChosen?.Invoke(id)));
        }

        if (state.OptionChoices.Count > 0)
        {
            _board.AddChild(Line(Loc.GetString(state.OptionIsMix ? "mr-station-score-options-mix" : "mr-station-score-options-header",
                ("threshold", MathF.Round(state.OptionThreshold)))));
            _board.AddChild(Cards(state.OptionChoices, id => OptionPicked?.Invoke(id)));
        }

        if (_board.ChildCount > 0)
            return;

        // MR. Nothing to choose: the board shows the goal.
        _board.AddChild(new Control { VerticalExpand = true });
        var goal = state.NextMilestone is { } next
            ? Loc.GetString("mr-station-score-board-goal",
                ("milestone", MathF.Round(next)),
                ("remaining", MathF.Max(0, MathF.Ceiling(next - state.Score))))
            : Loc.GetString("mr-station-score-all-milestones");
        var label = Line(goal);
        label.HorizontalAlignment = HAlignment.Center;
        _board.AddChild(label);
        _board.AddChild(new Control { VerticalExpand = true });
    }

    private void UpdateReward(MRStationScoreBoundUserInterfaceState state)
    {
        _rewardSection.Visible = state.RewardCount > 0;
        if (!_rewardSection.Visible)
            return;

        _rewardText.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-reward",
            ("details", Gives(state.RewardMoney, state.RewardCrates)))));
    }

    private void UpdateHeader(MRStationScoreBoundUserInterfaceState state)
    {
        _score.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-current",
            ("score", MathF.Round(state.Score)))));
        _score.ToolTip = state.StartScore > 0
            ? Loc.GetString("mr-station-score-start-tooltip", ("start", MathF.Round(state.StartScore)))
            : null;

        if (state.NextMilestone is { } next)
        {
            _progress.MinValue = state.PreviousMilestone;
            _progress.MaxValue = next;
            _progress.Value = Math.Clamp(state.Score, state.PreviousMilestone, next);
            _progressText.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-next-milestone",
                ("milestone", MathF.Round(next)),
                ("remaining", MathF.Max(0, MathF.Ceiling(next - state.Score))),
                ("reached", state.ReachedMilestones),
                ("total", state.TotalMilestones))));
        }
        else
        {
            _progress.MinValue = 0;
            _progress.MaxValue = 1;
            _progress.Value = 1;
            _progressText.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-all-milestones")));
        }

        _path.SetMessage(FormattedMessage.FromMarkupOrThrow(state.DirectionPath.Count > 0
            ? Loc.GetString("mr-station-score-direction",
                ("direction", string.Join(" → ", state.DirectionPath.Select(d => Loc.GetString(d)))))
            : Loc.GetString("mr-station-score-no-direction")));
    }

    private void UpdateTasks(MRStationScoreBoundUserInterfaceState state)
    {
        _tasks.RemoveAllChildren();

        // MR. Passive bonuses of the chosen direction (already in the score).
        if (state.PassiveBonuses.Count > 0)
        {
            _tasks.AddChild(Line(Loc.GetString("mr-station-score-bonus-header")));
            foreach (var bonus in state.PassiveBonuses)
            {
                _tasks.AddChild(Line("  " + Loc.GetString("mr-station-score-bonus-line",
                    ("name", Loc.GetString(bonus.Name)),
                    ("value", MathF.Round(bonus.Value)),
                    ("cap", MathF.Round(bonus.Cap)),
                    ("count", bonus.Count))));
            }
        }

        if (state.Tasks.Count == 0)
        {
            _tasks.AddChild(Line(Loc.GetString("mr-station-score-tasks-none")));
            return;
        }

        foreach (var task in state.Tasks)
        {
            _tasks.AddChild(TaskLine(task));
        }
    }

    #endregion

    #region Tab 2: next stage

    private void UpdateNext(MRStationScoreBoundUserInterfaceState state)
    {
        _next.RemoveAllChildren();

        if (state.NextMilestone is not { } next)
        {
            _next.AddChild(Line(Loc.GetString("mr-station-score-all-milestones")));
            return;
        }

        var head = Section(SectionColor, out var headBox, Gold);
        headBox.AddChild(Line(Loc.GetString("mr-station-score-next-header",
            ("milestone", MathF.Round(next)),
            ("remaining", MathF.Max(0, MathF.Ceiling(next - state.Score))))));
        if (state.NextMoney != 0)
            headBox.AddChild(Line(Loc.GetString("mr-station-score-next-money", ("money", state.NextMoney))));
        _next.AddChild(head);

        if (state.NextTasks.Count > 0)
        {
            var tasks = Section(SectionColor, out var taskBox);
            taskBox.AddChild(Line(Loc.GetString("mr-station-score-next-tasks")));
            foreach (var task in state.NextTasks)
            {
                taskBox.AddChild(TaskLine(task));
            }

            _next.AddChild(tasks);
        }

        if (state.NextOptions.Count > 0)
            _next.AddChild(Preview("mr-station-score-next-options", state.NextOptions));

        if (state.NextDirections.Count > 0)
            _next.AddChild(Preview("mr-station-score-next-directions", state.NextDirections));

        if (state.NextTasks.Count == 0 && state.NextOptions.Count == 0 && state.NextDirections.Count == 0)
            _next.AddChild(Line(Loc.GetString("mr-station-score-next-nothing")));
    }

    /// <summary>
    /// MR. Cards of what will be offered, on a blueprint, not clickable yet.
    /// </summary>
    private Control Preview(string header, List<MRDirectionChoiceData> choices)
    {
        var box = VBox(8);
        box.Margin = new Thickness(10);
        box.AddChild(Line(Loc.GetString(header)));
        box.AddChild(Cards(choices, null));

        var blueprint = new MRBlueprintBackground();
        blueprint.AddChild(box);
        return blueprint;
    }

    #endregion

    #region Tab 3: history and rooms

    private void UpdateHistory(MRStationScoreBoundUserInterfaceState state)
    {
        _history.RemoveAllChildren();

        if (state.History.Count == 0)
        {
            _history.AddChild(Line(Loc.GetString("mr-station-score-history-empty")));
            return;
        }

        // MR. Newest first.
        for (var i = state.History.Count - 1; i >= 0; i--)
        {
            _history.AddChild(HistoryRow(state.History[i]));
        }
    }

    private Control HistoryRow(MRHistoryEntryData entry)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
        };

        if (entry.Icon is { } icon)
            row.AddChild(Icon(icon, 1.5f, 48));

        var head = Loc.GetString("mr-station-score-history-row-head",
            ("time", $"{(int) entry.Time.TotalHours:D2}:{entry.Time.Minutes:D2}"),
            ("kind", Loc.GetString(entry.Kind)),
            ("threshold", MathF.Round(entry.Threshold)));
        var name = Loc.GetString("mr-station-score-history-row-name",
            ("name", FormattedMessage.EscapeText(Loc.GetString(entry.Name))),
            ("color", entry.Color.ToHex()),
            ("who", FormattedMessage.EscapeText(entry.Who)));
        var text = Line(head + "\n" + name);
        text.HorizontalExpand = true;
        text.VerticalAlignment = VAlignment.Center;
        row.AddChild(text);

        // MR. Coloured stripe on the left, like the underline of the cards.
        var box = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#141822"),
            BorderColor = entry.Color,
            BorderThickness = new Thickness(4, 0, 0, 0),
        };
        box.SetContentMarginOverride(StyleBox.Margin.All, 6);

        var panel = new PanelContainer { PanelOverride = box };
        panel.AddChild(row);
        return panel;
    }

    private void UpdateRooms(MRStationScoreBoundUserInterfaceState state)
    {
        _rooms.RemoveAllChildren();

        var shown = 0;
        foreach (var room in state.Rooms)
        {
            // MR. Rooms the score named (a built room type or a room recognized by content),
            // and unnamed rooms that lose points, so the crew sees what to fix.
            var typeWins = room.RoomType != null && room.TypeMultiplier >= room.CategoryMultiplier;
            var name = typeWins
                ? Loc.GetString(room.RoomType!)
                : room.CategoryRecognized && room.Category != null ? Loc.GetString(room.Category) : null;
            var losing = room.TrashPenalty + room.PuddlePenalty + room.DarkPenalty > 0;
            if (name == null && !losing)
                continue;

            name ??= Loc.GetString("mr-station-score-room-unnamed", ("tiles", room.Tiles));
            shown++;
            _rooms.AddChild(Line(Loc.GetString("mr-station-score-room",
                ("name", name),
                ("score", MathF.Round(room.Score)),
                ("multiplier", MathF.Round(room.Multiplier, 2)))));

            var effects = new List<string>();
            if (room.DecorBonus >= 0.01f)
                effects.Add(Loc.GetString("mr-station-score-room-decor", ("percent", Percent(room.DecorBonus))));
            if (room.TrashPenalty > 0)
                effects.Add(Loc.GetString("mr-station-score-room-trash", ("percent", Percent(room.TrashPenalty))));
            if (room.PuddlePenalty > 0)
                effects.Add(Loc.GetString("mr-station-score-room-puddles", ("percent", Percent(room.PuddlePenalty))));
            if (room.DarkPenalty >= 0.01f)
                effects.Add(Loc.GetString("mr-station-score-room-dark", ("percent", Percent(room.DarkPenalty))));
            if (effects.Count > 0)
                _rooms.AddChild(Line("    " + string.Join("  ", effects)));
        }

        if (shown == 0)
            _rooms.AddChild(Line(Loc.GetString("mr-station-score-rooms-none")));
    }

    #endregion

    #region Building blocks

    /// <summary>
    /// MR. Cards side by side. With <paramref name="pressed"/> null they only show what will come.
    /// </summary>
    private Control Cards(List<MRDirectionChoiceData> choices, Action<string>? pressed)
    {
        // MR. Up to 4 cards in a row: big milestones of version 2 offer up to 8 rewards.
        var row = new GridContainer
        {
            Columns = Math.Clamp(choices.Count, 1, 4),
            HSeparationOverride = 8,
            VSeparationOverride = 8,
        };

        foreach (var choice in choices)
        {
            row.AddChild(Card(choice, pressed));
        }

        return row;
    }

    /// <summary>
    /// MR. Tall card: picture on top, name, description, what it gives; coloured underline.
    /// </summary>
    private Control Card(MRDirectionChoiceData choice, Action<string>? pressed)
    {
        var content = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 2,
            Margin = new Thickness(4),
        };

        if (choice.Icon is { } icon)
        {
            var picture = Icon(icon, 2f, 64);
            picture.HorizontalAlignment = HAlignment.Center;
            content.AddChild(picture);
        }

        var name = Line($"[font size=12][bold]{FormattedMessage.EscapeText(Loc.GetString(choice.Name))}[/bold][/font]");
        name.HorizontalAlignment = HAlignment.Center;
        content.AddChild(name);
        content.AddChild(Line($"[color=#C8C8C8]{FormattedMessage.EscapeText(Loc.GetString(choice.Description))}[/color]"));

        if (choice.Money != 0 || choice.Crates != 0)
        {
            content.AddChild(new Control { VerticalExpand = true });
            content.AddChild(Line(Loc.GetString("mr-station-score-gives",
                ("details", Gives(choice.Money, choice.Crates)))));
        }

        Control body;
        if (pressed != null)
        {
            var button = new Button { HorizontalExpand = true, VerticalExpand = true, MinHeight = 150 };
            button.AddChild(content);
            var id = choice.Id;
            button.OnPressed += _ => pressed(id);
            body = button;
        }
        else
        {
            var panel = new PanelContainer
            {
                MinHeight = 140,
                PanelOverride = new StyleBoxFlat { BackgroundColor = CardColor },
            };
            panel.AddChild(content);
            body = panel;
        }

        var underline = new PanelContainer
        {
            HorizontalExpand = true,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.Transparent,
                BorderColor = choice.Color,
                BorderThickness = new Thickness(0, 0, 0, 4),
            },
        };
        underline.AddChild(body);
        return underline;
    }

    private TextureRect Icon(SpriteSpecifier icon, float scale, float size)
    {
        return new TextureRect
        {
            Texture = _entMan.System<SpriteSystem>().Frame0(icon),
            TextureScale = new Vector2(scale, scale),
            Stretch = TextureRect.StretchMode.KeepCentered,
            MinSize = new Vector2(size, size),
            VerticalAlignment = VAlignment.Center,
        };
    }

    private static RichTextLabel TaskLine(MRRoomTaskData task)
    {
        return Line(Loc.GetString(task.Built ? "mr-station-score-task-built" : "mr-station-score-task",
            ("room", Loc.GetString(task.RoomType)),
            ("multiplier", MathF.Round(task.Multiplier, 2))));
    }

    private static int Percent(float part)
    {
        return (int) MathF.Round(part * 100);
    }

    private static string Gives(int money, int crates)
    {
        var parts = new List<string>();
        if (money != 0)
            parts.Add(Loc.GetString("mr-station-score-reward-money", ("money", money)));
        if (crates != 0)
            parts.Add(Loc.GetString("mr-station-score-reward-crates", ("crates", crates)));
        return string.Join(" + ", parts);
    }

    private static ScrollContainer Page(params Control[] sections)
    {
        var content = VBox(8);
        content.Margin = new Thickness(8);
        foreach (var section in sections)
        {
            content.AddChild(section);
        }

        var scroll = new ScrollContainer { HorizontalExpand = true, VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(content);
        return scroll;
    }

    private static BoxContainer VBox(int separation)
    {
        return new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = separation };
    }

    private static PanelContainer Section(Color background, out BoxContainer content, Color? border = null)
    {
        var box = new StyleBoxFlat
        {
            BackgroundColor = background,
            BorderColor = border ?? background,
            BorderThickness = new Thickness(border != null ? 1 : 0),
        };
        box.SetContentMarginOverride(StyleBox.Margin.All, 8);

        content = VBox(4);
        var panel = new PanelContainer { PanelOverride = box };
        panel.AddChild(content);
        return panel;
    }

    private static RichTextLabel Line(string markup)
    {
        var label = new RichTextLabel();
        label.SetMessage(FormattedMessage.FromMarkupOrThrow(markup));
        return label;
    }

    #endregion
}
