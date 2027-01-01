using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. A sidebar tab: icon, name and a counter on the right. The open tab is highlighted with a gold strip.
/// </summary>
public sealed class MRSideTab : ContainerButton
{
    private static readonly Color HoverColor = Color.FromHex("#1B202B");
    private static readonly Color ActiveColor = Color.FromHex("#26314A");
    private static readonly Color BadgeColor = Color.FromHex("#3A4152");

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
        _badgeBox.BackgroundColor = urgent ? Gold : BadgeColor;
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
