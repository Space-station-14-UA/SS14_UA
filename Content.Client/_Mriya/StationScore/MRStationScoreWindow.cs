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
/// MR. Window of the construction terminal: score and progress to the next milestone, waiting reward,
/// direction choice, room tasks, rooms that give a bonus, and the "finish construction" button.
/// </summary>
public sealed class MRStationScoreWindow : FancyWindow
{
    [Dependency] private IEntityManager _entMan = default!;

    public event Action? RefreshPressed;
    public event Action<string>? DirectionChosen;
    public event Action? RewardClaimed;
    public event Action<string>? OptionPicked;

    // MR. Colours of the window. Sections are a bit transparent so the blueprint grid shows through.
    private static readonly Color SectionColor = Color.FromHex("#141C2ACC");
    private static readonly Color RewardColor = Color.FromHex("#2E2A16DD");
    private static readonly Color Gold = Color.FromHex("#E8C547");
    private static readonly Color BarBack = Color.FromHex("#0F0F14");
    private static readonly Color BarFill = Color.FromHex("#4CAF50");

    private readonly RichTextLabel _score = new();
    private readonly ProgressBar _progress;
    private readonly RichTextLabel _progressText = new();
    private readonly RichTextLabel _path = new();

    private readonly PanelContainer _rewardSection;
    private readonly RichTextLabel _rewardText = new();

    private readonly PanelContainer _choiceSection;
    private readonly BoxContainer _choices;

    private readonly PanelContainer _optionSection;
    private readonly RichTextLabel _optionTitle = new();
    private readonly BoxContainer _options;

    private readonly PanelContainer _taskSection;
    private readonly BoxContainer _tasks;

    private readonly BoxContainer _rooms;

    private MRConstructionHistoryWindow? _history;
    private List<MRHistoryEntryData> _historyEntries = new();

    public MRStationScoreWindow()
    {
        IoCManager.InjectDependencies(this);

        Title = Loc.GetString("mr-station-score-window-title");
        MinSize = new Vector2(520, 600);
        SetSize = new Vector2(540, 680);

        // MR. Score and progress.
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

        // MR. Waiting reward.
        var claim = new Button
        {
            Text = Loc.GetString("mr-station-score-claim"),
            HorizontalAlignment = HAlignment.Right,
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

        // MR. Direction choice.
        _choiceSection = Section(SectionColor, out var choiceBox, Gold);
        choiceBox.AddChild(SectionTitle("mr-station-score-choose-header"));
        _choices = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 6 };
        choiceBox.AddChild(_choices);

        // MR. Reward variants of a direction milestone.
        _optionSection = Section(SectionColor, out var optionBox, Gold);
        optionBox.AddChild(_optionTitle);
        _options = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 6 };
        optionBox.AddChild(_options);

        // MR. Room tasks of the chosen directions.
        _taskSection = Section(SectionColor, out var taskBox);
        taskBox.AddChild(SectionTitle("mr-station-score-tasks-header"));
        _tasks = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        taskBox.AddChild(_tasks);

        // MR. Rooms that give a bonus.
        var roomSection = Section(SectionColor, out var roomBox);
        roomBox.AddChild(SectionTitle("mr-station-score-rooms-header"));
        _rooms = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        roomBox.AddChild(_rooms);

        var content = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(8),
            SeparationOverride = 8,
        };
        content.AddChild(header);
        content.AddChild(_rewardSection);
        content.AddChild(_choiceSection);
        content.AddChild(_optionSection);
        content.AddChild(_taskSection);
        content.AddChild(roomSection);

        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(content);

        // MR. Buttons at the bottom.
        var refresh = new Button { Text = Loc.GetString("mr-station-score-refresh") };
        refresh.OnPressed += _ => RefreshPressed?.Invoke();
        var history = new Button
        {
            Text = Loc.GetString("mr-station-score-history"),
            HorizontalExpand = true,
            HorizontalAlignment = HAlignment.Right,
        };
        history.OnPressed += _ => OpenHistory();

        var footer = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(8, 0, 8, 8),
        };
        footer.AddChild(refresh);
        footer.AddChild(history);

        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        root.AddChild(scroll);
        root.AddChild(footer);

        var background = new MRBlueprintBackground();
        background.AddChild(root);
        ContentsContainer.AddChild(background);
    }

    private void OpenHistory()
    {
        if (_history is { Disposed: false })
        {
            _history.MoveToFront();
            return;
        }

        _history = new MRConstructionHistoryWindow();
        _history.Update(_historyEntries);
        _history.OpenCentered();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _history?.Close();
    }

    public void UpdateState(MRStationScoreBoundUserInterfaceState state)
    {
        if (!state.HasStation)
        {
            _score.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-no-station")));
            _progress.Visible = false;
            _rewardSection.Visible = _choiceSection.Visible = _optionSection.Visible = _taskSection.Visible = false;
            return;
        }

        UpdateHeader(state);
        UpdateReward(state);
        UpdateChoices(state);
        UpdateOptions(state);
        UpdateTasks(state);
        UpdateRooms(state);

        _historyEntries = state.History;
        if (_history is { Disposed: false })
            _history.Update(_historyEntries);
    }

    private void UpdateHeader(MRStationScoreBoundUserInterfaceState state)
    {
        _score.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-current",
            ("score", MathF.Round(state.Score)))));

        _progress.Visible = true;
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

    private void UpdateReward(MRStationScoreBoundUserInterfaceState state)
    {
        _rewardSection.Visible = state.RewardCount > 0;
        if (!_rewardSection.Visible)
            return;

        var parts = new List<string>();
        if (state.RewardMoney != 0)
            parts.Add(Loc.GetString("mr-station-score-reward-money", ("money", state.RewardMoney)));
        if (state.RewardCrates != 0)
            parts.Add(Loc.GetString("mr-station-score-reward-crates", ("crates", state.RewardCrates)));

        _rewardText.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-reward",
            ("details", string.Join(" + ", parts)))));
    }

    private void UpdateChoices(MRStationScoreBoundUserInterfaceState state)
    {
        _choices.RemoveAllChildren();
        _choiceSection.Visible = state.DirectionChoices.Count > 0;

        foreach (var choice in state.DirectionChoices)
        {
            _choices.AddChild(ChoiceButton(choice, id => DirectionChosen?.Invoke(id)));
        }
    }

    private void UpdateOptions(MRStationScoreBoundUserInterfaceState state)
    {
        _options.RemoveAllChildren();
        _optionSection.Visible = state.OptionChoices.Count > 0;
        if (!_optionSection.Visible)
            return;

        _optionTitle.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-options-header",
            ("threshold", MathF.Round(state.OptionThreshold)))));

        foreach (var option in state.OptionChoices)
        {
            _options.AddChild(ChoiceButton(option, id => OptionPicked?.Invoke(id)));
        }
    }

    /// <summary>
    /// MR. Big button with a picture, name, description and what it gives, underlined with its colour.
    /// </summary>
    private Control ChoiceButton(MRDirectionChoiceData choice, Action<string> pressed)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 10,
            Margin = new Thickness(6),
        };

        if (choice.Icon is { } icon)
        {
            row.AddChild(new TextureRect
            {
                Texture = _entMan.System<SpriteSystem>().Frame0(icon),
                TextureScale = new Vector2(2, 2),
                VerticalAlignment = VAlignment.Center,
                Stretch = TextureRect.StretchMode.KeepCentered,
                MinSize = new Vector2(64, 64),
            });
        }

        var text = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            VerticalAlignment = VAlignment.Center,
        };
        var name = new RichTextLabel();
        name.SetMessage(FormattedMessage.FromMarkupOrThrow($"[font size=14][bold]{FormattedMessage.EscapeText(Loc.GetString(choice.Name))}[/bold][/font]"));
        var description = new Label
        {
            Text = Loc.GetString(choice.Description),
            FontColorOverride = Color.LightGray,
            ClipText = false,
        };
        text.AddChild(name);
        text.AddChild(description);

        var gives = new List<string>();
        if (choice.Money != 0)
            gives.Add(Loc.GetString("mr-station-score-reward-money", ("money", choice.Money)));
        if (choice.Crates != 0)
            gives.Add(Loc.GetString("mr-station-score-reward-crates", ("crates", choice.Crates)));
        if (gives.Count > 0)
        {
            text.AddChild(new Label
            {
                Text = Loc.GetString("mr-station-score-gives", ("details", string.Join(" + ", gives))),
                FontColorOverride = Gold,
            });
        }
        row.AddChild(text);

        var button = new Button { HorizontalExpand = true, MinHeight = 76 };
        button.AddChild(row);
        var id = choice.Id;
        button.OnPressed += _ => pressed(id);

        // MR. Colour underline below the button.
        var underline = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.Transparent,
                BorderColor = choice.Color,
                BorderThickness = new Thickness(0, 0, 0, 4),
            },
        };
        underline.AddChild(button);
        return underline;
    }

    private void UpdateTasks(MRStationScoreBoundUserInterfaceState state)
    {
        _tasks.RemoveAllChildren();
        _taskSection.Visible = state.Tasks.Count > 0;

        foreach (var task in state.Tasks)
        {
            _tasks.AddChild(Line(Loc.GetString(task.Built ? "mr-station-score-task-built" : "mr-station-score-task",
                ("room", Loc.GetString(task.RoomType)),
                ("multiplier", MathF.Round(task.Multiplier, 2)))));
        }
    }

    private void UpdateRooms(MRStationScoreBoundUserInterfaceState state)
    {
        _rooms.RemoveAllChildren();

        var shown = 0;
        foreach (var room in state.Rooms)
        {
            // MR. Only rooms that are something: a built room type or a room recognized by content.
            var typeWins = room.RoomType != null && room.TypeMultiplier >= room.CategoryMultiplier;
            string? name = typeWins
                ? Loc.GetString(room.RoomType!)
                : room.CategoryRecognized && room.Category != null ? Loc.GetString(room.Category) : null;
            if (name == null)
                continue;

            shown++;
            _rooms.AddChild(Line(Loc.GetString("mr-station-score-room",
                ("name", name),
                ("score", MathF.Round(room.Score)),
                ("multiplier", MathF.Round(room.Multiplier, 2)))));
        }

        if (shown == 0)
            _rooms.AddChild(Line(Loc.GetString("mr-station-score-rooms-none")));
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

        content = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 4 };
        var panel = new PanelContainer { PanelOverride = box };
        panel.AddChild(content);
        return panel;
    }

    private static RichTextLabel SectionTitle(string loc)
    {
        return Line(Loc.GetString(loc));
    }

    private static RichTextLabel Line(string markup)
    {
        var label = new RichTextLabel();
        label.SetMessage(FormattedMessage.FromMarkupOrThrow(markup));
        return label;
    }
}
