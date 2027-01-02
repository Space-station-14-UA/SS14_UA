using System.Numerics;
using Content.Client.Stylesheets;
using Content.Shared._Mriya.StationScore;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. Sidebar like a browser: a small score card on top, one tab per page with icons and counters,
/// tools at the bottom (refresh and help).
/// </summary>
public sealed class MRStationScoreSidebar : PanelContainer
{
    private static readonly SpriteSpecifier RefreshIcon =
        new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/refresh.svg.192dpi.png"));

    [Dependency] private IEntityManager _entMan = default!;

    public event Action<MRStationScorePage>? PageSelected;
    public event Action? RefreshPressed;

    private readonly RichTextLabel _score = new();
    private readonly ProgressBar _progress = Bar(6, Gold, new Thickness(0, 2, 0, 0));
    private readonly RichTextLabel _next = new();
    private readonly List<(MRStationScorePage Page, MRSideTab Tab)> _tabs = new();
    private readonly MRStationScorePage _helpPage;
    private readonly Button _helpButton;

    public MRStationScoreSidebar(IEnumerable<MRStationScorePage> tabPages, MRStationScorePage helpPage)
    {
        IoCManager.InjectDependencies(this);
        _helpPage = helpPage;
        PanelOverride = new StyleBoxFlat { BackgroundColor = SidebarColor };

        var sidebar = VBox(2);
        sidebar.MinWidth = 200;
        sidebar.Margin = new Thickness(6);

        // MR. Score card on top: always visible, whatever tab is open.
        var card = Section(SectionColor, out var cardBox);
        cardBox.AddChild(_score);
        cardBox.AddChild(_progress);
        cardBox.AddChild(_next);
        card.Margin = new Thickness(0, 0, 0, 8);
        sidebar.AddChild(card);

        foreach (var page in tabPages)
        {
            var tab = new MRSideTab(Frame(page.TabIcon), Loc.GetString(page.TitleId));
            tab.OnPressed += _ => PageSelected?.Invoke(page);
            _tabs.Add((page, tab));
            sidebar.AddChild(tab);
        }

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
        _helpButton = ToolButton(helpPage.TabIcon, null);
        _helpButton.ToolTip = Loc.GetString(helpPage.TitleId);
        _helpButton.ToggleMode = true;
        _helpButton.OnPressed += _ => PageSelected?.Invoke(_helpPage);
        tools.AddChild(refresh);
        tools.AddChild(_helpButton);
        sidebar.AddChild(tools);

        AddChild(sidebar);
    }

    /// <summary>
    /// MR. Highlights the tab (or the help button) of the open page.
    /// </summary>
    public void Select(MRStationScorePage page)
    {
        foreach (var (tabPage, tab) in _tabs)
        {
            tab.Pressed = tabPage == page;
        }

        _helpButton.Pressed = page == _helpPage;
    }

    /// <summary>
    /// MR. Score card and tab counters, updated with every state.
    /// </summary>
    public void Update(MRStationScoreBoundUserInterfaceState state)
    {
        _score.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-side-score",
            ("score", MRNumberFormat.Format(state.Score)))));
        if (state.NextMilestone is { } next)
        {
            _progress.Visible = true;
            _progress.MinValue = state.PreviousMilestone;
            _progress.MaxValue = next;
            _progress.Value = Math.Clamp(state.Score, state.PreviousMilestone, next);
            _next.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-side-next",
                ("milestone", MRNumberFormat.Format(next)))));
        }
        else
        {
            _progress.Visible = false;
            _next.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-side-done")));
        }

        foreach (var (page, tab) in _tabs)
        {
            var (text, urgent) = page.Badge(state);
            tab.SetBadge(text, urgent);
        }
    }

    private Button ToolButton(SpriteSpecifier icon, string? text)
    {
        var button = new Button { MinHeight = 30, StyleClasses = { StyleClass.ButtonSquare } };
        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 6 };
        row.AddChild(new TextureRect
        {
            Texture = Frame(icon),
            TextureScale = new Vector2(0.4f, 0.4f),
            Stretch = TextureRect.StretchMode.KeepCentered,
            MinSize = new Vector2(20, 20),
        });
        if (text != null)
            row.AddChild(new Label { Text = text, VAlign = Label.VAlignMode.Center });
        button.AddChild(row);
        return button;
    }

    private Texture Frame(SpriteSpecifier icon)
    {
        return _entMan.System<SpriteSystem>().Frame0(icon);
    }
}
