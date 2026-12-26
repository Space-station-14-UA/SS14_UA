using Content.Server.Examine;
using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Events;
using Content.Shared._Mriya.Rts.Systems;
using Robust.Shared.Map;

namespace Content.Server._Mriya.Rts.Systems;

public sealed partial class ServerRtsCommanderSystem : EntitySystem
{
    [Dependency] private RtsSystem _rts = default!;
    [Dependency] private ExamineSystem _examine = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<RtsToggleModeEvent>(OnToggleMode);
        SubscribeNetworkEvent<RtsSelectEntitiesEvent>(OnSelectEntities);
        SubscribeNetworkEvent<RtsClearSelectionEvent>(OnClearSelection);

        SubscribeLocalEvent<RtsControllableComponent, EntityTerminatingEvent>(OnUnitTerminating);
    }

    private void OnToggleMode(RtsToggleModeEvent args, EntitySessionEventArgs ev)
    {
        if (ev.SenderSession.AttachedEntity is not { } user)
            return;

        if (!TryComp<RtsCommanderComponent>(user, out var commander))
            return;

        commander.IsActive = args.Active;
        if (!commander.IsActive)
            commander.SelectedEntities.Clear();

        Dirty(user, commander);
    }

    private void OnSelectEntities(RtsSelectEntitiesEvent args, EntitySessionEventArgs ev)
    {
        if (ev.SenderSession.AttachedEntity is not { } user)
            return;

        if (!TryComp<RtsCommanderComponent>(user, out var commander) || !commander.IsActive)
            return;

        if (!args.Additive)
            commander.SelectedEntities.Clear();

        foreach (var netEnt in args.Entities)
        {
            if (!TryGetEntity(netEnt, out var uid) || !TryComp<RtsControllableComponent>(uid.Value, out var controllable))
                continue;

            if (!_rts.CanControl((user, commander), (uid.Value, controllable)))
                continue;

            // Player PVS / range check
            if (!_examine.InRangeUnOccluded(user, uid.Value, commander.VisionRange))
                continue;

            if (args.Additive && args.Toggle && commander.SelectedEntities.Contains(netEnt))
                commander.SelectedEntities.Remove(netEnt);
            else
                commander.SelectedEntities.Add(netEnt);
        }

        Dirty(user, commander);
    }

    private void OnClearSelection(RtsClearSelectionEvent args, EntitySessionEventArgs ev)
    {
        if (ev.SenderSession.AttachedEntity is not { } user)
            return;

        if (!TryComp<RtsCommanderComponent>(user, out var commander))
            return;

        commander.SelectedEntities.Clear();
        Dirty(user, commander);
    }

    private void OnUnitTerminating(Entity<RtsControllableComponent> ent, ref EntityTerminatingEvent args)
    {
        var netEnt = GetNetEntity(ent);
        var query = EntityQueryEnumerator<RtsCommanderComponent>();
        while (query.MoveNext(out var uid, out var commander))
        {
            if (commander.SelectedEntities.Remove(netEnt))
                Dirty(uid, commander);
        }
    }
}
