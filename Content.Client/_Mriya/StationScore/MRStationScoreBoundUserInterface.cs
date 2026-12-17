using Content.Shared._Mriya.StationScore;
using Robust.Client.UserInterface;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Client side of the station score terminal.
/// </summary>
public sealed class MRStationScoreBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private MRStationScoreWindow? _window;

    public MRStationScoreBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<MRStationScoreWindow>();
        _window.RefreshPressed += () => SendMessage(new MRStationScoreRefreshMessage());
        _window.DirectionChosen += id => SendMessage(new MRConstructionChooseDirectionMessage(id));
        _window.RewardClaimed += () => SendMessage(new MRConstructionClaimRewardMessage());
        _window.OptionPicked += id => SendMessage(new MRConstructionPickOptionMessage(id));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is MRStationScoreBoundUserInterfaceState scoreState)
            _window?.UpdateState(scoreState);
    }
}
