using System.Numerics;
using Content.Client._Mriya.StationScore.UI;
using Content.Client.UserInterface.Controls;
using Content.Shared._Mriya.StationScore;
using Robust.Client.UserInterface.Controls;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Window of the construction terminal (DESIGN.md 5.3): the sidebar on the left, the open page on the right.
/// Pages: tasks, choice, rooms, log; help opens from the «?» button. Each page is its own class in UI/.
/// </summary>
public sealed class MRStationScoreWindow : FancyWindow
{
    public event Action? RefreshPressed;
    public event Action<string>? DirectionChosen;
    public event Action? RewardClaimed;
    public event Action<string>? OptionPicked;

    private readonly MRTasksPage _tasks = new();
    private readonly MRChoicePage _choice = new();
    private readonly MRRoomsPage _rooms = new();
    private readonly MRLogPage _log = new();
    private readonly MRHelpPage _help = new();
    private readonly MRStationScorePage[] _pages;
    private readonly MRStationScoreSidebar _sidebar;

    private MRStationScoreBoundUserInterfaceState? _state;

    public MRStationScoreWindow()
    {
        Title = Loc.GetString("mr-station-score-window-title");
        MinSize = new Vector2(560, 420);
        SetSize = new Vector2(900, 700);

        _pages = [_tasks, _choice, _rooms, _log, _help];
        _sidebar = new MRStationScoreSidebar([_tasks, _choice, _rooms, _log], _help);

        _sidebar.PageSelected += ShowPage;
        _sidebar.RefreshPressed += () => RefreshPressed?.Invoke();
        _tasks.ChoiceRequested += () => ShowPage(_choice);
        _choice.DirectionChosen += id => DirectionChosen?.Invoke(id);
        _choice.RewardClaimed += () => RewardClaimed?.Invoke();
        _choice.OptionPicked += id => OptionPicked?.Invoke(id);

        var pages = new PanelContainer { HorizontalExpand = true, VerticalExpand = true };
        foreach (var page in _pages)
        {
            pages.AddChild(page);
        }

        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        root.AddChild(_sidebar);
        root.AddChild(Divider(true));
        root.AddChild(pages);
        ContentsContainer.AddChild(root);

        ShowPage(_tasks);
    }

    public void UpdateState(MRStationScoreBoundUserInterfaceState state)
    {
        // MR. The same state applied again changes nothing.
        if (ReferenceEquals(state, _state))
            return;

        _state = state;
        if (!state.HasStation)
        {
            _tasks.ShowNoStation();
            return;
        }

        _sidebar.Update(state);
        foreach (var page in _pages)
        {
            page.Update(state);
        }
    }

    private void ShowPage(MRStationScorePage shown)
    {
        foreach (var page in _pages)
        {
            page.Visible = page == shown;
        }

        _sidebar.Select(shown);
    }
}
