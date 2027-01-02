using Content.Shared._Mriya.StationScore;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. One page of the construction terminal: a title bar with the tab icon on top, scrolling content below.
/// Each page fills itself from the terminal state and may show a counter on its sidebar tab.
/// </summary>
public abstract class MRStationScorePage : BoxContainer
{
    [Dependency] protected IEntityManager EntMan = default!;

    private readonly BoxContainer _content;

    /// <summary>
    /// MR. Name of the page (a locale id), also shown on its sidebar tab.
    /// </summary>
    public string TitleId { get; }

    public SpriteSpecifier TabIcon { get; }

    protected MRStationScorePage(string titleId, SpriteSpecifier tabIcon)
    {
        IoCManager.InjectDependencies(this);

        TitleId = titleId;
        TabIcon = tabIcon;
        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        VerticalExpand = true;

        // MR. Title bar, like the page heading in a browser.
        var titleBar = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            Margin = new Thickness(10, 8, 10, 6),
        };
        titleBar.AddChild(Icon(Frame(tabIcon), 1.5f, 32));
        titleBar.AddChild(Line(Loc.GetString("mr-station-score-page-title", ("title", Loc.GetString(titleId)))));

        _content = VBox(8);
        _content.Margin = new Thickness(8);
        var scroll = new ScrollContainer { HorizontalExpand = true, VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(_content);

        AddChild(titleBar);
        AddChild(Divider(false));
        AddChild(scroll);
    }

    /// <summary>
    /// MR. Fills the page from a new state. Called only for a station that exists.
    /// </summary>
    public abstract void Update(MRStationScoreBoundUserInterfaceState state);

    /// <summary>
    /// MR. Counter on the sidebar tab; null hides it. Urgent counters are gold.
    /// </summary>
    public virtual (string? Text, bool Urgent) Badge(MRStationScoreBoundUserInterfaceState state)
    {
        return (null, false);
    }

    protected void AddSection(Control section)
    {
        _content.AddChild(section);
    }

    protected Texture Frame(SpriteSpecifier icon)
    {
        return EntMan.System<SpriteSystem>().Frame0(icon);
    }
}
