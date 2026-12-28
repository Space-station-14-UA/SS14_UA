using Robust.Shared.GameStates;

namespace Content.Shared.Billiards;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BilliardCueComponent : Component
{
    [DataField, AutoNetworkedField]
    public int DebugLevel; // 0..3
}
