using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._Mriya.StationScore;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. History of everything command chose this round: directions, sub-directions and reward variants.
/// </summary>
public sealed class MRConstructionHistoryWindow : FancyWindow
{
    [Dependency] private IEntityManager _entMan = default!;

    private static readonly Color RowColor = Color.FromHex("#141C2ACC");

    private readonly BoxContainer _list;

    public MRConstructionHistoryWindow()
    {
        IoCManager.InjectDependencies(this);

        Title = Loc.GetString("mr-station-score-history-title");
        MinSize = new Vector2(420, 360);
        SetSize = new Vector2(460, 480);

        _list = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(8),
            SeparationOverride = 6,
        };

        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(_list);

        var background = new MRBlueprintBackground();
        background.AddChild(scroll);
        ContentsContainer.AddChild(background);
    }

    public void Update(List<MRHistoryEntryData> entries)
    {
        _list.RemoveAllChildren();

        if (entries.Count == 0)
        {
            var empty = new RichTextLabel();
            empty.SetMessage(FormattedMessage.FromMarkupOrThrow(Loc.GetString("mr-station-score-history-empty")));
            _list.AddChild(empty);
            return;
        }

        foreach (var entry in entries)
        {
            _list.AddChild(Row(entry));
        }
    }

    private Control Row(MRHistoryEntryData entry)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
        };

        if (entry.Icon is { } icon)
        {
            row.AddChild(new TextureRect
            {
                Texture = _entMan.System<SpriteSystem>().Frame0(icon),
                TextureScale = new Vector2(1.5f, 1.5f),
                Stretch = TextureRect.StretchMode.KeepCentered,
                MinSize = new Vector2(48, 48),
                VerticalAlignment = VAlignment.Center,
            });
        }

        var text = new RichTextLabel { HorizontalExpand = true, VerticalAlignment = VAlignment.Center };
        var head = Loc.GetString("mr-station-score-history-row-head",
            ("time", $"{(int) entry.Time.TotalHours:D2}:{entry.Time.Minutes:D2}"),
            ("kind", Loc.GetString(entry.Kind)),
            ("threshold", MathF.Round(entry.Threshold)));
        var name = Loc.GetString("mr-station-score-history-row-name",
            ("name", FormattedMessage.EscapeText(Loc.GetString(entry.Name))),
            ("color", entry.Color.ToHex()),
            ("who", FormattedMessage.EscapeText(entry.Who)));
        text.SetMessage(FormattedMessage.FromMarkupOrThrow(head + "\n" + name));
        row.AddChild(text);

        // MR. Row with a coloured stripe on the left, like the choice buttons.
        var box = new StyleBoxFlat
        {
            BackgroundColor = RowColor,
            BorderColor = entry.Color,
            BorderThickness = new Thickness(4, 0, 0, 0),
        };
        box.SetContentMarginOverride(StyleBox.Margin.All, 6);

        var panel = new PanelContainer { PanelOverride = box };
        panel.AddChild(row);
        return panel;
    }
}
