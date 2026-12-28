using Content.Shared.Billiards;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.Player;

namespace Content.Server.Billiards;

public sealed partial class BilliardCueRelaySystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<BilliardCueAimEvent>(OnAim);
    }

    private void OnAim(BilliardCueAimEvent ev, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } user)
            return;

        if (ev.State != CueNetState.None && !HasComp<BilliardCueComponent>(_hands.GetActiveItem(user)))
            return;

        var relay = new BilliardCueAimEvent(GetNetEntity(user), ev.Ball, ev.State, ev.Power);
        RaiseNetworkEvent(relay, Filter.Pvs(user).RemovePlayer(args.SenderSession));
    }
}
