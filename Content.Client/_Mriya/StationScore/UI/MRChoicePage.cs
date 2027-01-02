using Content.Client.Stylesheets;
using Content.Shared._Mriya.StationScore;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. "Choice" page: the reward to claim, direction and option cards with their contents,
/// or a dimmed preview of the next milestone when there is nothing to choose.
/// The page only sends the player's choice; the server checks it and gives the reward.
/// </summary>
public sealed class MRChoicePage : MRStationScorePage
{
    private static readonly SpriteSpecifier PageIcon =
        new SpriteSpecifier.Rsi(new ResPath("/Textures/Objects/Decoration/present.rsi"), "present");

    public event Action<string>? DirectionChosen;
    public event Action? RewardClaimed;
    public event Action<string>? OptionPicked;

    private readonly BoxContainer _choice = VBox(8);

    public MRChoicePage() : base("mr-station-score-tab-choice", PageIcon)
    {
        AddSection(_choice);
    }

    public override (string? Text, bool Urgent) Badge(MRStationScoreBoundUserInterfaceState state)
    {
        var choice = state.OptionChoices.Count > 0 || state.DirectionChoices.Count > 0 || state.RewardCount > 0;
        return (choice ? "!" : null, true);
    }

    public override void Update(MRStationScoreBoundUserInterfaceState state)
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

        UpdatePreview(state);
    }

    /// <summary>
    /// MR. Nothing to choose now: a dimmed preview of the next milestone.
    /// </summary>
    private void UpdatePreview(MRStationScoreBoundUserInterfaceState state)
    {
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

        var top = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        if (choice.Icon is { } icon)
            top.AddChild(Icon(Frame(icon), 1.5f, 48));
        top.AddChild(text);

        var content = VBox(2);
        content.AddChild(top);

        var items = EntMan.System<MRRewardContentsSystem>().Describe(choice.Spawns);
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

    private static string Gives(int money, int crates)
    {
        var parts = new List<string>();
        if (money != 0)
            parts.Add(Loc.GetString("mr-station-score-reward-money", ("money", MRNumberFormat.Format(money))));
        if (crates != 0)
            parts.Add(Loc.GetString("mr-station-score-reward-crates", ("crates", crates)));
        return string.Join(" + ", parts);
    }
}
