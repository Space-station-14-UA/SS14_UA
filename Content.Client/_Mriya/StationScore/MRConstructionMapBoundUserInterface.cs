using Content.Client._Mriya.StationScore.UI;
using Content.Shared._Mriya.StationScore;
using Robust.Client.UserInterface;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Client side of the construction map.
/// </summary>
public sealed class MRConstructionMapBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private MRConstructionMapWindow? _window;

    public MRConstructionMapBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<MRConstructionMapWindow>();
        _window.Title = EntMan.GetComponent<MetaDataComponent>(Owner).EntityName;
        _window.Track(Owner);
        _window.RefreshPressed += () => SendMessage(new MRConstructionMapRefreshMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is MRConstructionMapBoundUserInterfaceState mapState)
            _window?.UpdateState(mapState);
    }
}
