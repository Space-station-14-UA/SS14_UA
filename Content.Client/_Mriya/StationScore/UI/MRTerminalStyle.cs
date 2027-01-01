using System.Numerics;
using Content.Shared._Mriya.StationScore;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. Colours and small building blocks shared by the parts of the construction terminal window.
/// Only plain controls, no game data.
/// </summary>
public static class MRTerminalStyle
{
    public static readonly Color SectionColor = Color.FromHex("#1B1F2A");
    public static readonly Color CallColor = Color.FromHex("#2E2A16");
    public static readonly Color CardColor = Color.FromHex("#0B1A33");
    public static readonly Color TaskColor = Color.FromHex("#141822");
    public static readonly Color SidebarColor = Color.FromHex("#0A0C11");
    public static readonly Color DividerColor = Color.FromHex("#2A2F3B");
    public static readonly Color Gold = Color.FromHex("#E8C547");
    public static readonly Color BarBack = Color.FromHex("#0F0F14");
    public static readonly Color BarFill = Color.FromHex("#4CAF50");
    public static readonly Color Dimmed = new(1f, 1f, 1f, 0.55f);

    // MR. Room states.
    public static readonly Color Bad = Color.FromHex("#E05A4F");
    public static readonly Color Warn = Color.FromHex("#E8A23A");
    public static readonly Color Good = Color.FromHex("#7FD17F");
    public static readonly Color Grey = Color.FromHex("#8A8A8A");
    public static readonly Color Bright = Color.FromHex("#FFE45C");

    public static BoxContainer VBox(int separation)
    {
        return new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = separation };
    }

    public static PanelContainer Section(Color background, out BoxContainer content, Color? border = null)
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

    public static RichTextLabel Line(string markup)
    {
        var label = new RichTextLabel();
        label.SetMessage(FormattedMessage.FromMarkupOrThrow(markup));
        return label;
    }

    public static PanelContainer Divider(bool vertical)
    {
        return new PanelContainer
        {
            MinSize = vertical ? new Vector2(1, 0) : new Vector2(0, 1),
            PanelOverride = new StyleBoxFlat { BackgroundColor = DividerColor },
        };
    }

    public static TextureRect Icon(Texture texture, float scale, float size)
    {
        return new TextureRect
        {
            Texture = texture,
            TextureScale = new Vector2(scale, scale),
            Stretch = TextureRect.StretchMode.KeepCentered,
            MinSize = new Vector2(size, size),
            VerticalAlignment = Control.VAlignment.Top,
        };
    }

    public static ProgressBar Bar(float height, Color fill, Thickness margin)
    {
        return new ProgressBar
        {
            MinHeight = height,
            Margin = margin,
            BackgroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = BarBack },
            ForegroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = fill },
        };
    }

    public static string MilestoneName(string? name, float threshold)
    {
        return name != null
            ? Loc.GetString(name)
            : Loc.GetString("mr-construction-milestone-default", ("threshold", MRNumberFormat.Format(threshold)));
    }

    public static int Percent(float part)
    {
        return (int) MathF.Round(part * 100);
    }
}
