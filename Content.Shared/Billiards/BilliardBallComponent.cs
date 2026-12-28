using Robust.Shared.GameStates;

namespace Content.Shared.Billiards;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BilliardBallComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Number;
}

[RegisterComponent]
public sealed partial class RollingSphereComponent : Component
{
    /// <summary>
    /// Радіус кулі в юнітах карти (1 тайл = 1.0f).
    /// </summary>
    [DataField]
    public float Radius = 0.042f;
}
