using System.Numerics;
using Content.Shared._Mriya.Rts.Prototypes;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Client._Mriya.Rts.UI;

/// <summary>
/// Bottom-centered RTS command bar docked above the hands HUD.
/// </summary>
public sealed class RtsCommandBar : PanelContainer
{
    private readonly Label _selectionLabel;
    private readonly BoxContainer _buttonsContainer;

    public Vector2 PanelSize => Size;

    public event Action<ProtoId<RtsCommandPrototype>>? OnCommandPressed;

    public RtsCommandBar()
    {
        LayoutContainer.SetAnchorAndMarginPreset(this, LayoutContainer.LayoutPreset.CenterBottom);
        LayoutContainer.SetGrowHorizontal(this, LayoutContainer.GrowDirection.Both);
        LayoutContainer.SetGrowVertical(this, LayoutContainer.GrowDirection.Begin);
        Margin = new Thickness(0, 0, 0, 140);
        MouseFilter = MouseFilterMode.Stop;
        Visible = false;

        PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#181A20DD"),
            BorderColor = Color.FromHex("#454D5A"),
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 8,
            ContentMarginRightOverride = 8,
            ContentMarginTopOverride = 6,
            ContentMarginBottomOverride = 6,
        };

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
        };

        _selectionLabel = new Label
        {
            HorizontalAlignment = HAlignment.Center,
            Text = "Selected: 0",
        };

        _buttonsContainer = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            SeparationOverride = 6,
        };

        root.AddChild(_selectionLabel);
        root.AddChild(_buttonsContainer);
        AddChild(root);
    }

    /// <summary>
    /// Updates the displayed selection count and command buttons.
    /// </summary>
    public void UpdateCommands(
        int selectedCount,
        IReadOnlyList<ProtoId<RtsCommandPrototype>> commands,
        ProtoId<RtsCommandPrototype>? pendingCommand)
    {
        _selectionLabel.Text = pendingCommand is { } pending
            ? $"Selected: {selectedCount} | Target: {pending.Id} (RMB to cancel)"
            : $"Selected: {selectedCount}";

        _buttonsContainer.RemoveAllChildren();

        foreach (var cmd in commands)
        {
            var isPending = pendingCommand == cmd;
            var btn = new Button
            {
                Text = isPending ? $"[{cmd.Id}]" : cmd.Id,
                MinSize = new Vector2(72, 28),
            };

            btn.OnPressed += _ => OnCommandPressed?.Invoke(cmd);
            _buttonsContainer.AddChild(btn);
        }
    }
}
