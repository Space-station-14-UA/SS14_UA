using System.Linq;
using Content.Client.Stylesheets;
using Content.Shared._Mriya.StationScore;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. "Tasks" page: call to choose, goal, score and progress, hint tasks (expandable), passive bonuses.
/// </summary>
public sealed class MRTasksPage : MRStationScorePage
{
    private static readonly SpriteSpecifier PageIcon =
        new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Misc/folders.rsi"), "folder-white");

    /// <summary>
    /// MR. The call button: open the choice page.
    /// </summary>
    public event Action? ChoiceRequested;

    private readonly PanelContainer _call;
    private readonly RichTextLabel _callText = new();
    private readonly RichTextLabel _goal = new();
    private readonly RichTextLabel _score = new();
    private readonly RichTextLabel _negative = new();
    private readonly ProgressBar _progress = Bar(14, BarFill, new Thickness(0, 4));
    private readonly RichTextLabel _progressText = new();
    private readonly RichTextLabel _path = new();
    private readonly RichTextLabel _tasksHeader = new();
    private readonly BoxContainer _tasks = VBox(4);
    private readonly PanelContainer _bonusSection;
    private readonly BoxContainer _bonuses = VBox(2);

    /// <summary>
    /// MR. Expanded hint tasks: stay open until the player closes them, across updates.
    /// </summary>
    private readonly HashSet<string> _expanded = new();

    private MRStationScoreBoundUserInterfaceState? _state;

    public MRTasksPage() : base("mr-station-score-tab-current", PageIcon)
    {
        _call = Section(CallColor, out var callBox, Gold);
        _callText.HorizontalExpand = true;
        var callButton = new Button
        {
            Text = Loc.GetString("mr-station-score-call-open"),
            StyleClasses = { StyleClass.Positive },
            HorizontalAlignment = HAlignment.Left,
        };
        callButton.OnPressed += _ => ChoiceRequested?.Invoke();
        callBox.AddChild(_callText);
        callBox.AddChild(callButton);

        var header = Section(SectionColor, out var headerBox);
        headerBox.AddChild(_goal);
        headerBox.AddChild(_score);
        headerBox.AddChild(_negative);
        headerBox.AddChild(_progress);
        headerBox.AddChild(_progressText);
        headerBox.AddChild(_path);

        var taskSection = Section(SectionColor, out var taskBox);
        taskBox.AddChild(_tasksHeader);
        taskBox.AddChild(_tasks);

        _bonusSection = Section(SectionColor, out var bonusBox);
        bonusBox.AddChild(Line(Loc.GetString("mr-station-score-bonus-header")));
        bonusBox.AddChild(_bonuses);

        AddSection(_call);
        AddSection(header);
        AddSection(taskSection);
        AddSection(_bonusSection);
    }

    public override (string? Text, bool Urgent) Badge(MRStationScoreBoundUserInterfaceState state)
    {
        var open = state.Hints.Count(h => !h.Done && !h.Advice);
        return (open > 0 ? open.ToString() : null, false);
    }

    /// <summary>
    /// MR. The terminal is not on a station: nothing to show but a note.
    /// </summary>
    public void ShowNoStation()
    {
        _call.Visible = false;
        _goal.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-no-station")));
    }

    public override void Update(MRStationScoreBoundUserInterfaceState state)
    {
        _state = state;
        UpdateCall(state);
        UpdateHeader(state);
        UpdateTasks(state);
        UpdateBonuses(state);
    }

    private void UpdateCall(MRStationScoreBoundUserInterfaceState state)
    {
        var choice = state.OptionChoices.Count > 0 || state.DirectionChoices.Count > 0;
        _call.Visible = choice || state.RewardCount > 0;
        if (!_call.Visible)
            return;

        _callText.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString(choice
            ? "mr-station-score-call-choice"
            : "mr-station-score-call-reward")));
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
        var room = task.Room == null ? string.Empty : Loc.GetString(task.Room);
        var name = Loc.GetString(task.Name, ("room", room));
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
                    ("text", FormattedMessage.EscapeText(Loc.GetString(description, ("room", room)))))));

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
}
