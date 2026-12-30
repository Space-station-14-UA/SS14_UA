using System.Linq;
using System.Numerics;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared._Mriya.StationScore;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Window of the construction terminal (DESIGN.md 5.3). Four tabs on the left:
/// 1) current: goal, score, call to choose, hint tasks (expandable), what gives points, how to play;
/// 2) choice: reward and direction cards with their contents, or a dimmed preview of the next milestone;
/// 3) rooms: rooms the score sees; 4) log: the history of choices. Help opens from the «?» button.
/// Every page scrolls; texts wrap, nothing is cut.
/// </summary>
public sealed partial class MRStationScoreWindow : FancyWindow
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IComponentFactory _factory = default!;

    public event Action? RefreshPressed;
    public event Action<string>? DirectionChosen;
    public event Action? RewardClaimed;
    public event Action<string>? OptionPicked;

    // MR. Colours of the window.
    private static readonly Color SectionColor = Color.FromHex("#1B1F2A");
    private static readonly Color CallColor = Color.FromHex("#2E2A16");
    private static readonly Color CardColor = Color.FromHex("#0B1A33");
    private static readonly Color TaskColor = Color.FromHex("#141822");
    private static readonly Color Gold = Color.FromHex("#E8C547");
    private static readonly Color BarBack = Color.FromHex("#0F0F14");
    private static readonly Color BarFill = Color.FromHex("#4CAF50");
    private static readonly Color Dimmed = new(1f, 1f, 1f, 0.55f);

    private const int ChoiceTab = 1;

    private readonly Control[] _pages;
    private readonly MRSideTab[] _tabs;

    // MR. Sidebar like a browser: a small score card on top, tabs with icons and counters, tools at the bottom.
    private static readonly Color SidebarColor = Color.FromHex("#0A0C11");
    private static readonly Color DividerColor = Color.FromHex("#2A2F3B");
    private readonly RichTextLabel _sideScore = new();
    private readonly ProgressBar _sideProgress;
    private readonly RichTextLabel _sideNext = new();
    private readonly Button _helpButton;
    private const int HelpPage = 4;

    private static readonly SpriteSpecifier TasksTabIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Misc/folders.rsi"), "folder-white");
    private static readonly SpriteSpecifier ChoiceTabIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Decoration/present.rsi"), "present");
    private static readonly SpriteSpecifier RoomsTabIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Devices/station_beacon.rsi"), "icon");
    private static readonly SpriteSpecifier LogTabIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Misc/bureaucracy.rsi"), "paper");
    private static readonly SpriteSpecifier RefreshIcon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/refresh.svg.192dpi.png"));
    private static readonly SpriteSpecifier HelpIcon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/information.svg.192dpi.png"));

    // MR. Tab 1: current.
    private readonly PanelContainer _call;
    private readonly RichTextLabel _callText = new();
    private readonly Button _callButton;
    private readonly RichTextLabel _goal = new();
    private readonly RichTextLabel _score = new();
    private readonly RichTextLabel _negative = new();
    private readonly ProgressBar _progress;
    private readonly RichTextLabel _progressText = new();
    private readonly RichTextLabel _path = new();
    private readonly RichTextLabel _tasksHeader = new();
    private readonly BoxContainer _tasks;
    private readonly PanelContainer _bonusSection;
    private readonly BoxContainer _bonuses;

    // MR. Tab 2: choice.
    private readonly BoxContainer _choice;

    // MR. Tab 3: rooms and log.
    private readonly BoxContainer _history;
    private readonly BoxContainer _rooms;

    /// <summary>
    /// MR. Expanded hint tasks: stay open until the player closes them, across updates.
    /// </summary>
    private readonly HashSet<string> _expanded = new();
    private MRStationScoreBoundUserInterfaceState? _state;

    public MRStationScoreWindow()
    {
        IoCManager.InjectDependencies(this);

        Title = Loc.GetString("mr-station-score-window-title");
        MinSize = new Vector2(560, 420);
        SetSize = new Vector2(900, 700);

        // MR. Tab 1.
        _call = Section(CallColor, out var callBox, Gold);
        _callText.HorizontalExpand = true;
        _callButton = new Button { StyleClasses = { StyleClass.Positive }, HorizontalAlignment = HAlignment.Left };
        callBox.AddChild(_callText);
        callBox.AddChild(_callButton);

        _progress = new ProgressBar
        {
            MinHeight = 14,
            Margin = new Thickness(0, 4),
            BackgroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = BarBack },
            ForegroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = BarFill },
        };
        var header = Section(SectionColor, out var headerBox);
        headerBox.AddChild(_goal);
        headerBox.AddChild(_score);
        headerBox.AddChild(_negative);
        headerBox.AddChild(_progress);
        headerBox.AddChild(_progressText);
        headerBox.AddChild(_path);

        var taskSection = Section(SectionColor, out var taskBox);
        taskBox.AddChild(_tasksHeader);
        _tasks = VBox(4);
        taskBox.AddChild(_tasks);

        _bonusSection = Section(SectionColor, out var bonusBox);
        bonusBox.AddChild(Line(Loc.GetString("mr-station-score-bonus-header")));
        _bonuses = VBox(2);
        bonusBox.AddChild(_bonuses);

        var pointsSection = Section(SectionColor, out var pointsBox);
        pointsBox.AddChild(Line(Loc.GetString("mr-station-score-points-header")));
        pointsBox.AddChild(Line(Loc.GetString("mr-station-score-points-text")));

        var helpSection = Section(SectionColor, out var helpBox);
        helpBox.AddChild(Line(Loc.GetString("mr-station-score-help-header")));
        helpBox.AddChild(Line(Loc.GetString("mr-station-score-help-text")));

        var current = Page(_call, header, taskSection, _bonusSection);

        // MR. Tab 2.
        _choice = VBox(8);
        var choice = Page(_choice);

        // MR. Tab 3.
        var roomSection = Section(SectionColor, out var roomBox);
        roomBox.AddChild(Line(Loc.GetString("mr-station-score-rooms-header")));
        _rooms = VBox(2);
        roomBox.AddChild(_rooms);

        var historySection = Section(SectionColor, out var historyBox);
        historyBox.AddChild(Line(Loc.GetString("mr-station-score-history-header")));
        _history = VBox(6);
        historyBox.AddChild(_history);

        var rooms = Page(roomSection);

        // MR. Tab 4.
        var log = Page(historySection);

        // MR. Help: opened by the «?» button at the bottom of the sidebar, like browser settings.
        var help = Page(pointsSection, helpSection);

        _pages = [current, choice, rooms, log, help];
        string[] titles = ["mr-station-score-tab-current", "mr-station-score-tab-choice", "mr-station-score-tab-rooms", "mr-station-score-tab-log", "mr-station-score-tab-help"];
        SpriteSpecifier[] icons = [TasksTabIcon, ChoiceTabIcon, RoomsTabIcon, LogTabIcon, HelpIcon];

        // MR. Sidebar.
        var sidebar = VBox(2);
        sidebar.MinWidth = 200;
        sidebar.Margin = new Thickness(6, 6, 6, 6);

        // MR. Score card on top: always visible, whatever tab is open.
        _sideProgress = new ProgressBar
        {
            MinHeight = 6,
            Margin = new Thickness(0, 2, 0, 0),
            BackgroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = BarBack },
            ForegroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = Gold },
        };
        var card = Section(SectionColor, out var cardBox);
        cardBox.AddChild(_sideScore);
        cardBox.AddChild(_sideProgress);
        cardBox.AddChild(_sideNext);
        card.Margin = new Thickness(0, 0, 0, 8);
        sidebar.AddChild(card);

        _tabs = new MRSideTab[4];
        for (var i = 0; i < _tabs.Length; i++)
        {
            var index = i;
            var tab = new MRSideTab(_entMan.System<SpriteSystem>().Frame0(icons[i]), Loc.GetString(titles[i]));
            tab.OnPressed += _ => ShowPage(index);
            _tabs[i] = tab;
            sidebar.AddChild(tab);
        }

        _callButton.OnPressed += _ => ShowPage(ChoiceTab);

        sidebar.AddChild(new Control { VerticalExpand = true });
        sidebar.AddChild(Divider(false));

        // MR. Tools at the bottom, like the icons under browser tabs.
        var tools = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 4,
            Margin = new Thickness(0, 6, 0, 0),
        };
        var refresh = ToolButton(RefreshIcon, Loc.GetString("mr-station-score-refresh"));
        refresh.HorizontalExpand = true;
        refresh.OnPressed += _ => RefreshPressed?.Invoke();
        _helpButton = ToolButton(HelpIcon, null);
        _helpButton.ToolTip = Loc.GetString("mr-station-score-tab-help");
        _helpButton.ToggleMode = true;
        _helpButton.OnPressed += _ => ShowPage(HelpPage);
        tools.AddChild(refresh);
        tools.AddChild(_helpButton);
        sidebar.AddChild(tools);

        var sidePanel = new PanelContainer { PanelOverride = new StyleBoxFlat { BackgroundColor = SidebarColor } };
        sidePanel.AddChild(sidebar);

        // MR. Each page gets a title bar on top, like the page heading in a browser.
        var pages = new PanelContainer { HorizontalExpand = true, VerticalExpand = true };
        for (var i = 0; i < _pages.Length; i++)
        {
            var titleBar = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Horizontal,
                SeparationOverride = 8,
                Margin = new Thickness(10, 8, 10, 6),
            };
            titleBar.AddChild(Icon(icons[i], 1.5f, 32));
            titleBar.AddChild(Line(Loc.GetString("mr-station-score-page-title", ("title", Loc.GetString(titles[i])))));

            var wrap = VBox(0);
            wrap.AddChild(titleBar);
            wrap.AddChild(Divider(false));
            wrap.AddChild(_pages[i]);
            _pages[i] = wrap;
            pages.AddChild(wrap);
        }

        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        root.AddChild(sidePanel);
        root.AddChild(Divider(true));
        root.AddChild(pages);
        ContentsContainer.AddChild(root);

        ShowPage(0);
    }

    private void ShowPage(int index)
    {
        for (var i = 0; i < _pages.Length; i++)
        {
            _pages[i].Visible = i == index;
        }

        for (var i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].Pressed = i == index;
        }

        _helpButton.Pressed = index == HelpPage;
    }

    /// <summary>
    /// MR. Score card and tab counters, updated with every state.
    /// </summary>
    private void UpdateSidebar(MRStationScoreBoundUserInterfaceState state)
    {
        _sideScore.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-side-score",
            ("score", MRNumberFormat.Format(state.Score)))));
        if (state.NextMilestone is { } next)
        {
            _sideProgress.Visible = true;
            _sideProgress.MinValue = state.PreviousMilestone;
            _sideProgress.MaxValue = next;
            _sideProgress.Value = Math.Clamp(state.Score, state.PreviousMilestone, next);
            _sideNext.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-side-next",
                ("milestone", MRNumberFormat.Format(next)))));
        }
        else
        {
            _sideProgress.Visible = false;
            _sideNext.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-side-done")));
        }

        var open = state.Hints.Count(h => !h.Done && !h.Advice);
        _tabs[0].SetBadge(open > 0 ? open.ToString() : null, false);
        var choice = state.OptionChoices.Count > 0 || state.DirectionChoices.Count > 0 || state.RewardCount > 0;
        _tabs[ChoiceTab].SetBadge(choice ? "!" : null, true);
        _tabs[2].SetBadge(state.Rooms.Count > 0 ? state.Rooms.Count.ToString() : null, false);
        _tabs[3].SetBadge(state.History.Count > 0 ? state.History.Count.ToString() : null, false);
    }

    private Button ToolButton(SpriteSpecifier icon, string? text)
    {
        var button = new Button { MinHeight = 30, StyleClasses = { StyleClass.ButtonSquare } };
        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 6 };
        row.AddChild(new TextureRect
        {
            Texture = _entMan.System<SpriteSystem>().Frame0(icon),
            TextureScale = new Vector2(0.4f, 0.4f),
            Stretch = TextureRect.StretchMode.KeepCentered,
            MinSize = new Vector2(20, 20),
        });
        if (text != null)
            row.AddChild(new Label { Text = text, VAlign = Label.VAlignMode.Center });
        button.AddChild(row);
        return button;
    }

    private static PanelContainer Divider(bool vertical)
    {
        return new PanelContainer
        {
            MinSize = vertical ? new Vector2(1, 0) : new Vector2(0, 1),
            PanelOverride = new StyleBoxFlat { BackgroundColor = DividerColor },
        };
    }

    /// <summary>
    /// MR. A sidebar tab: icon, name and a counter on the right. The open tab is highlighted with a gold strip.
    /// </summary>
    private sealed class MRSideTab : ContainerButton
    {
        private static readonly Color HoverColor = Color.FromHex("#1B202B");
        private static readonly Color ActiveColor = Color.FromHex("#26314A");

        private readonly StyleBoxFlat? _box;
        private readonly PanelContainer? _strip;
        private readonly PanelContainer _badge;
        private readonly StyleBoxFlat _badgeBox = new();
        private readonly Label _badgeText = new() { Align = Label.AlignMode.Center };

        public MRSideTab(Texture icon, string text)
        {
            ToggleMode = true;
            MinHeight = 40;
            _box = new StyleBoxFlat();
            StyleBoxOverride = _box;

            var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8 };
            _strip = new PanelContainer
            {
                MinWidth = 3,
                PanelOverride = new StyleBoxFlat { BackgroundColor = Gold },
            };
            row.AddChild(_strip);
            row.AddChild(new TextureRect
            {
                Texture = icon,
                TextureScale = new Vector2(1.5f, 1.5f),
                Stretch = TextureRect.StretchMode.KeepCentered,
                MinSize = new Vector2(32, 32),
                VerticalAlignment = VAlignment.Center,
            });
            row.AddChild(new Label { Text = text, HorizontalExpand = true, VAlign = Label.VAlignMode.Center });

            _badgeBox.SetContentMarginOverride(StyleBox.Margin.Horizontal, 6);
            _badge = new PanelContainer
            {
                PanelOverride = _badgeBox,
                MinWidth = 22,
                VerticalAlignment = VAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Visible = false,
            };
            _badge.AddChild(_badgeText);
            row.AddChild(_badge);
            AddChild(row);
            DrawModeChanged();
        }

        /// <summary>
        /// MR. Counter on the right of the tab; null hides it. Urgent counters are gold.
        /// </summary>
        public void SetBadge(string? text, bool urgent)
        {
            _badge.Visible = text != null;
            _badgeText.Text = text ?? string.Empty;
            _badgeBox.BackgroundColor = urgent ? Gold : Color.FromHex("#3A4152");
            _badgeText.FontColorOverride = urgent ? Color.Black : Color.White;
        }

        protected override void DrawModeChanged()
        {
            base.DrawModeChanged();

            // MR. Called by the base constructor before the fields exist.
            if (_box == null || _strip == null)
                return;

            _box.BackgroundColor = Pressed
                ? ActiveColor
                : DrawMode == DrawModeEnum.Hover ? HoverColor : Color.Transparent;
            _strip.Modulate = Pressed ? Color.White : Color.Transparent;
        }
    }

    public void UpdateState(MRStationScoreBoundUserInterfaceState state)
    {
        // MR. The same state applied again changes nothing.
        if (ReferenceEquals(state, _state))
            return;

        _state = state;
        if (!state.HasStation)
        {
            _call.Visible = false;
            _goal.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-no-station")));
            return;
        }

        UpdateCall(state);
        UpdateSidebar(state);
        UpdateHeader(state);
        UpdateTasks(state);
        UpdateBonuses(state);
        UpdateChoice(state);
        UpdateHistory(state);
        UpdateRooms(state);
    }

    #region Tab 1: current

    private void UpdateCall(MRStationScoreBoundUserInterfaceState state)
    {
        var choice = state.OptionChoices.Count > 0 || state.DirectionChoices.Count > 0;
        _call.Visible = choice || state.RewardCount > 0;
        if (!_call.Visible)
            return;

        _callText.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString(choice
            ? "mr-station-score-call-choice"
            : "mr-station-score-call-reward")));
        _callButton.Text = Loc.GetString("mr-station-score-call-open");
    }

    private void UpdateHeader(MRStationScoreBoundUserInterfaceState state)
    {
        _score.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-current",
            ("score", MRNumberFormat.Format(state.Score)))));
        // MR. Below zero: the station is worth less than at round start (DESIGN.md 4.1).
        _negative.Visible = state.Score < 0;
        if (_negative.Visible)
            _negative.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-negative")));

        _score.ToolTip = state.StartScore > 0
            ? Loc.GetString("mr-station-score-start-tooltip", ("start", MRNumberFormat.Format(state.StartScore)))
            : null;

        if (state.NextMilestone is { } next)
        {
            _goal.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-goal",
                ("milestone", MRNumberFormat.Format(next)),
                ("name", MilestoneName(state.NextMilestoneName, next)))));
            _progress.MinValue = state.PreviousMilestone;
            _progress.MaxValue = next;
            _progress.Value = Math.Clamp(state.Score, state.PreviousMilestone, next);
            _progressText.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-next-milestone",
                ("milestone", MRNumberFormat.Format(next)),
                ("remaining", MRNumberFormat.Format(MathF.Max(0, MathF.Ceiling(next - state.Score)))))));
        }
        else
        {
            _goal.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-all-milestones")));
            _progress.MinValue = 0;
            _progress.MaxValue = 1;
            _progress.Value = 1;
            _progressText.SetMessage(new FormattedMessage());
        }

        _path.SetMessage(FormattedMessage.FromMarkupOrThrow(state.DirectionPath.Count > 0
            ? Loc.GetString("mr-station-score-direction",
                ("direction", string.Join(" → ", state.DirectionPath.Select(d => Loc.GetString(d)))))
            : Loc.GetString("mr-station-score-no-direction")));
    }

    private void UpdateTasks(MRStationScoreBoundUserInterfaceState state)
    {
        _tasks.RemoveAllChildren();

        _tasksHeader.SetMessage(FormattedMessage.FromMarkupOrThrow(state.NextMilestone is { } next
            ? Loc.GetString("mr-station-score-tasks-header", ("name", MilestoneName(state.NextMilestoneName, next)))
            : Loc.GetString("mr-station-score-tasks-header-done")));

        if (state.Hints.Count == 0)
        {
            _tasks.AddChild(Line(Loc.GetString("mr-station-score-tasks-none")));
            return;
        }

        foreach (var task in state.Hints)
        {
            _tasks.AddChild(TaskRow(task));
        }
    }

    /// <summary>
    /// MR. Hint task: a header with the overall checkbox; pressing it shows the conditions with progress.
    /// </summary>
    private Control TaskRow(MRHintTaskData task)
    {
        var expanded = _expanded.Contains(task.Key);
        var name = Loc.GetString(task.Name, ("room", task.Room == null ? string.Empty : Loc.GetString(task.Room)));
        var mark = task.Advice ? "mr-station-score-mark-advice" : task.Done ? "mr-station-score-mark-done" : "mr-station-score-mark-todo";

        var head = new Button { HorizontalExpand = true, StyleClasses = { StyleClass.ButtonSquare } };
        var headText = Line(Loc.GetString("mr-station-score-task-head",
            ("mark", Loc.GetString(mark)),
            ("arrow", Loc.GetString(expanded ? "mr-station-score-arrow-open" : "mr-station-score-arrow-closed")),
            ("name", FormattedMessage.EscapeText(name))));
        headText.Margin = new Thickness(4, 2);
        head.AddChild(headText);
        head.OnPressed += _ =>
        {
            if (!_expanded.Remove(task.Key))
                _expanded.Add(task.Key);

            if (_state != null)
                UpdateTasks(_state);
        };

        var box = VBox(2);
        box.AddChild(head);

        if (expanded)
        {
            var details = VBox(2);
            details.Margin = new Thickness(24, 2, 4, 4);
            if (task.Description is { } description)
                details.AddChild(Line(Loc.GetString("mr-station-score-task-description",
                    ("text", FormattedMessage.EscapeText(Loc.GetString(description,
                        ("room", task.Room == null ? string.Empty : Loc.GetString(task.Room))))))));

            foreach (var line in task.Lines)
            {
                details.AddChild(Line(ConditionText(line)));
            }

            if (task.Advice)
                details.AddChild(Line(Loc.GetString("mr-station-score-task-advice-note")));

            box.AddChild(details);
        }

        var panel = new PanelContainer { PanelOverride = new StyleBoxFlat { BackgroundColor = TaskColor } };
        panel.AddChild(box);
        return panel;
    }

    private static string ConditionText(MRHintLineData line)
    {
        var text = Loc.GetString(line.Text,
            ("current", line.Current),
            ("needed", line.Needed),
            ("name", line.Name == null ? string.Empty : Loc.TryGetString(line.Name, out var n) ? n : line.Name));
        if (line.YesNo)
            text += ": " + Loc.GetString(line.Done ? "mr-station-score-yes" : "mr-station-score-no");

        return Loc.GetString("mr-station-score-condition",
            ("mark", Loc.GetString(line.Done ? "mr-station-score-mark-done" : "mr-station-score-mark-todo")),
            ("text", FormattedMessage.EscapeText(text)));
    }

    private void UpdateBonuses(MRStationScoreBoundUserInterfaceState state)
    {
        _bonuses.RemoveAllChildren();
        _bonusSection.Visible = state.PassiveBonuses.Count > 0;
        foreach (var bonus in state.PassiveBonuses)
        {
            _bonuses.AddChild(Line(Loc.GetString("mr-station-score-bonus-line",
                ("name", Loc.GetString(bonus.Name)),
                ("value", MRNumberFormat.Format(bonus.Value)),
                ("cap", bonus.Cap),
                ("capText", MRNumberFormat.Format(bonus.Cap)),
                ("count", bonus.Count))));
        }
    }

    #endregion

    #region Tab 2: choice

    private void UpdateChoice(MRStationScoreBoundUserInterfaceState state)
    {
        _choice.RemoveAllChildren();

        if (state.RewardCount > 0)
        {
            var reward = Section(CallColor, out var rewardBox, Gold);
            rewardBox.AddChild(Line(Loc.GetString("mr-station-score-reward",
                ("details", Gives(state.RewardMoney, state.RewardCrates)))));
            var claim = new Button
            {
                Text = Loc.GetString("mr-station-score-claim"),
                StyleClasses = { StyleClass.Positive },
                HorizontalAlignment = HAlignment.Left,
            };
            claim.OnPressed += _ => RewardClaimed?.Invoke();
            rewardBox.AddChild(claim);
            _choice.AddChild(reward);
        }

        if (state.DirectionChoices.Count > 0)
        {
            _choice.AddChild(Line(Loc.GetString("mr-station-score-choose-header")));
            AddCards(state.DirectionChoices, id => DirectionChosen?.Invoke(id), null);
        }

        if (state.OptionChoices.Count > 0)
        {
            _choice.AddChild(Line(state.OptionIsMix
                ? Loc.GetString("mr-station-score-options-mix", ("threshold", MRNumberFormat.Format(state.OptionThreshold)))
                : Loc.GetString("mr-station-score-options-header",
                    ("name", MilestoneName(state.OptionMilestoneName, state.OptionThreshold)))));
            _choice.AddChild(Line(Loc.GetString("mr-station-score-options-note")));
            AddCards(state.OptionChoices, id => OptionPicked?.Invoke(id), null);
        }

        if (state.DirectionChoices.Count > 0 || state.OptionChoices.Count > 0)
            return;

        // MR. Nothing to choose now: a dimmed preview of the next milestone.
        if (state.NextMilestone is not { } next)
        {
            _choice.AddChild(Line(Loc.GetString("mr-station-score-all-milestones")));
            return;
        }

        var head = Section(SectionColor, out var headBox);
        headBox.AddChild(Line(Loc.GetString("mr-station-score-preview-header",
            ("name", MilestoneName(state.NextMilestoneName, next)),
            ("milestone", MRNumberFormat.Format(next)))));
        if (state.NextMoney != 0)
            headBox.AddChild(Line(Loc.GetString("mr-station-score-preview-money", ("money", MRNumberFormat.Format(state.NextMoney)))));
        if (state.NextOptions.Count == 0 && state.NextDirections.Count == 0)
            headBox.AddChild(Line(Loc.GetString("mr-station-score-preview-nothing")));
        _choice.AddChild(head);

        var locked = Loc.GetString("mr-station-score-locked", ("milestone", MRNumberFormat.Format(next)));
        if (state.NextOptions.Count > 0)
        {
            _choice.AddChild(Line(Loc.GetString("mr-station-score-preview-options")));
            AddCards(state.NextOptions, null, locked);
        }

        if (state.NextDirections.Count > 0)
        {
            _choice.AddChild(Line(Loc.GetString("mr-station-score-preview-directions")));
            AddCards(state.NextDirections, null, locked);
        }
    }

    /// <summary>
    /// MR. Cards one under another, full width, so long texts wrap instead of being cut.
    /// </summary>
    private void AddCards(List<MRDirectionChoiceData> choices, Action<string>? pressed, string? locked)
    {
        foreach (var choice in choices)
        {
            _choice.AddChild(Card(choice, pressed, locked));
        }
    }

    /// <summary>
    /// MR. Card: picture and name, one sentence, contents item by item, money; a button or "opens at N".
    /// </summary>
    private Control Card(MRDirectionChoiceData choice, Action<string>? pressed, string? locked)
    {
        var text = VBox(2);
        text.HorizontalExpand = true;
        text.AddChild(Line(Loc.GetString("mr-station-score-card-name",
            ("name", FormattedMessage.EscapeText(Loc.GetString(choice.Name))))));
        text.AddChild(Line(Loc.GetString("mr-station-score-card-description",
            ("text", FormattedMessage.EscapeText(Loc.GetString(choice.Description))))));

        var top = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8 };
        if (choice.Icon is { } icon)
            top.AddChild(Icon(icon, 1.5f, 48));
        top.AddChild(text);

        var content = VBox(2);
        content.AddChild(top);

        var items = MRRewardContents.Describe(choice.Spawns, _proto, _factory, _entMan);
        if (items.Count > 0)
        {
            content.AddChild(Line(Loc.GetString("mr-station-score-card-contents")));
            foreach (var (name, count) in items)
            {
                content.AddChild(Line(Loc.GetString("mr-station-score-card-item",
                    ("name", FormattedMessage.EscapeText(name)),
                    ("count", MRNumberFormat.Format(count)))));
            }
        }

        if (choice.Money != 0)
            content.AddChild(Line(Loc.GetString("mr-station-score-card-money", ("money", MRNumberFormat.Format(choice.Money)))));

        if (pressed != null)
        {
            var button = new Button
            {
                Text = Loc.GetString("mr-station-score-card-pick"),
                StyleClasses = { StyleClass.Positive },
                HorizontalAlignment = HAlignment.Left,
                Margin = new Thickness(0, 4, 0, 0),
            };
            var id = choice.Id;
            button.OnPressed += _ => pressed(id);
            content.AddChild(button);
        }
        else if (locked != null)
        {
            content.AddChild(Line(Loc.GetString("mr-station-score-card-locked", ("text", locked))));
        }

        var box = new StyleBoxFlat
        {
            BackgroundColor = CardColor,
            BorderColor = choice.Color,
            BorderThickness = new Thickness(4, 0, 0, 0),
        };
        box.SetContentMarginOverride(StyleBox.Margin.All, 8);

        var panel = new PanelContainer { PanelOverride = box };
        if (locked != null)
            panel.Modulate = Dimmed;
        panel.AddChild(content);
        return panel;
    }

    #endregion

    #region Tab 3: rooms and log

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
            ("threshold", MRNumberFormat.Format(entry.Threshold)));
        var name = Loc.GetString("mr-station-score-history-row-name",
            ("name", FormattedMessage.EscapeText(Loc.GetString(entry.Name))),
            ("color", entry.Color.ToHex()),
            ("who", FormattedMessage.EscapeText(entry.Who)));
        var text = Line(head + "\n" + name);
        text.HorizontalExpand = true;
        text.VerticalAlignment = VAlignment.Center;
        row.AddChild(text);

        // MR. Coloured stripe on the left, like the cards.
        var box = new StyleBoxFlat
        {
            BackgroundColor = TaskColor,
            BorderColor = entry.Color,
            BorderThickness = new Thickness(4, 0, 0, 0),
        };
        box.SetContentMarginOverride(StyleBox.Margin.All, 6);

        var panel = new PanelContainer { PanelOverride = box };
        panel.AddChild(row);
        return panel;
    }

    // MR. Room icons: sprites of the game, tinted by state.
    private static readonly SpriteSpecifier LightIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Power/light_bulb.rsi"), "normal");
    private static readonly SpriteSpecifier DirtIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Specific/Janitorial/trashbag.rsi"), "icon-3");
    private static readonly SpriteSpecifier FillIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Structures/Storage/Crates/generic.rsi"), "icon");
    private static readonly SpriteSpecifier SizeIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tiles/tile.rsi"), "dark");
    private static readonly SpriteSpecifier AirIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tanks/oxygen.rsi"), "icon");
    private static readonly SpriteSpecifier BeaconIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Devices/station_beacon.rsi"), "icon");
    private static readonly SpriteSpecifier EquipmentIcon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Tools/wrench.rsi"), "icon");

    private static readonly Color Bad = Color.FromHex("#E05A4F");
    private static readonly Color Warn = Color.FromHex("#E8A23A");
    private static readonly Color Good = Color.FromHex("#7FD17F");
    private static readonly Color Grey = Color.FromHex("#8A8A8A");
    private static readonly Color Bright = Color.FromHex("#FFE45C");

    /// <summary>
    /// MR. Legend above the room list: what each icon means.
    /// </summary>
    private Control RoomLegend()
    {
        var box = VBox(2);
        box.AddChild(Line(Loc.GetString("mr-room-legend-header")));
        // MR. Three icons per line with plain labels: one long line of wrapping texts was wider than the page
        // and made the whole list jump every frame.
        var row = new GridContainer { Columns = 6, HSeparationOverride = 6, VSeparationOverride = 2 };
        void Add(SpriteSpecifier icon, Color color, string text)
        {
            row.AddChild(RoomIcon(icon, color, null));
            row.AddChild(new Label { Text = Loc.GetString(text), MinWidth = 110, VAlign = Label.VAlignMode.Center });
        }

        Add(LightIcon, Color.White, "mr-room-legend-light");
        Add(DirtIcon, Warn, "mr-room-legend-dirt");
        Add(FillIcon, Good, "mr-room-legend-fill");
        Add(SizeIcon, Warn, "mr-room-legend-size");
        Add(AirIcon, Good, "mr-room-legend-air");
        Add(BeaconIcon, Color.White, "mr-room-legend-type");
        box.AddChild(row);
        box.AddChild(Line(Loc.GetString("mr-room-legend-hint")));
        return box;
    }

    private TextureRect RoomIcon(SpriteSpecifier icon, Color color, string? tooltip)
    {
        var rect = Icon(icon, 1f, 32);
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
    /// MR. What the room list showed last time. The game can resend the same state every frame:
    /// rebuilding the list each time made it flicker, so it is rebuilt only when something changed.
    /// </summary>
    private string? _roomsShown;

    private void UpdateRooms(MRStationScoreBoundUserInterfaceState state)
    {
        var rows = new List<Control>();
        var shownText = new System.Text.StringBuilder();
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

            var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
            var markup = Loc.GetString("mr-station-score-room-row",
                ("name", FormattedMessage.EscapeText(name)),
                ("score", MRNumberFormat.Format(room.Score)),
                ("multiplier", room.Multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));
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
        _rooms.AddChild(RoomLegend());
        foreach (var row in rows)
        {
            _rooms.AddChild(row);
        }

        if (shown == 0)
            _rooms.AddChild(Line(Loc.GetString("mr-station-score-rooms-none")));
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

    #endregion

    #region Building blocks

    private static string MilestoneName(string? name, float threshold)
    {
        return name != null
            ? Loc.GetString(name)
            : Loc.GetString("mr-construction-milestone-default", ("threshold", MRNumberFormat.Format(threshold)));
    }

    private TextureRect Icon(SpriteSpecifier icon, float scale, float size)
    {
        return new TextureRect
        {
            Texture = _entMan.System<SpriteSystem>().Frame0(icon),
            TextureScale = new Vector2(scale, scale),
            Stretch = TextureRect.StretchMode.KeepCentered,
            MinSize = new Vector2(size, size),
            VerticalAlignment = VAlignment.Top,
        };
    }

    private static int Percent(float part)
    {
        return (int) MathF.Round(part * 100);
    }

    private static string Gives(int money, int crates)
    {
        var parts = new List<string>();
        if (money != 0)
            parts.Add(Loc.GetString("mr-station-score-reward-money", ("money", MRNumberFormat.Format(money))));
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
