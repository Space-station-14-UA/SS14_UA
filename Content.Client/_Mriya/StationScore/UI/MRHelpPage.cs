using Content.Shared._Mriya.StationScore;
using Robust.Shared.Utility;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. Help page, opened by the «?» button under the tabs: what gives points and how to play. Texts only.
/// </summary>
public sealed class MRHelpPage : MRStationScorePage
{
    public static readonly SpriteSpecifier PageIcon =
        new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/information.svg.192dpi.png"));

    public MRHelpPage() : base("mr-station-score-tab-help", PageIcon)
    {
        var points = Section(SectionColor, out var pointsBox);
        pointsBox.AddChild(Line(Loc.GetString("mr-station-score-points-header")));
        pointsBox.AddChild(Line(Loc.GetString("mr-station-score-points-text")));

        var help = Section(SectionColor, out var helpBox);
        helpBox.AddChild(Line(Loc.GetString("mr-station-score-help-header")));
        helpBox.AddChild(Line(Loc.GetString("mr-station-score-help-text")));

        AddSection(points);
        AddSection(help);
    }

    public override void Update(MRStationScoreBoundUserInterfaceState state)
    {
    }
}
