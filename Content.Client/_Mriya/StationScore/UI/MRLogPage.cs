using Content.Shared._Mriya.StationScore;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. "Log" page: the history of choices, newest first.
/// </summary>
public sealed class MRLogPage : MRStationScorePage
{
    private static readonly SpriteSpecifier PageIcon =
        new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Misc/bureaucracy.rsi"), "paper");

    private readonly BoxContainer _history = VBox(6);

    public MRLogPage() : base("mr-station-score-tab-log", PageIcon)
    {
        var section = Section(SectionColor, out var box);
        box.AddChild(Line(Loc.GetString("mr-station-score-history-header")));
        box.AddChild(_history);
        AddSection(section);
    }

    public override (string? Text, bool Urgent) Badge(MRStationScoreBoundUserInterfaceState state)
    {
        return (state.History.Count > 0 ? state.History.Count.ToString() : null, false);
    }

    public override void Update(MRStationScoreBoundUserInterfaceState state)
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
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 8,
        };

        if (entry.Icon is { } icon)
            row.AddChild(Icon(Frame(icon), 1.5f, 48));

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
}
