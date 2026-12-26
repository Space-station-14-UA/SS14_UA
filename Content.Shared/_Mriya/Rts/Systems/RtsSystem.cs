using Content.Shared._Mriya.Rts.Components;
using Content.Shared._Mriya.Rts.Events;
using Content.Shared._Mriya.Rts.Prototypes;
using Content.Shared.Actions;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.Rts.Systems;

public sealed class RtsSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedActionsSystem _actions = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RtsCommanderComponent, ComponentStartup>(OnCommanderStartup);
        SubscribeLocalEvent<RtsCommanderComponent, ComponentShutdown>(OnCommanderShutdown);
        SubscribeLocalEvent<RtsCommanderComponent, RtsToggleModeActionEvent>(OnToggleModeAction);
    }

    private void OnCommanderStartup(Entity<RtsCommanderComponent> ent, ref ComponentStartup args)
    {
        _actions.AddAction(ent.Owner, ref ent.Comp.ToggleActionEntity, ent.Comp.ToggleAction);
        _actions.SetToggled(ent.Comp.ToggleActionEntity, ent.Comp.IsActive);
        Dirty(ent);
    }

    private void OnCommanderShutdown(Entity<RtsCommanderComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Owner, ent.Comp.ToggleActionEntity);
    }

    private void OnToggleModeAction(Entity<RtsCommanderComponent> ent, ref RtsToggleModeActionEvent args)
    {
        if (args.Handled)
            return;

        ToggleCommanderMode(ent);
        args.Handled = true;
    }

    /// <summary>
    /// Enables or disables RTS commander mode, syncs the hotbar action state,
    /// clears selection when disabled, and raises <see cref="RtsModeToggledEvent"/>.
    /// </summary>
    public void SetCommanderActive(Entity<RtsCommanderComponent> commander, bool active)
    {
        if (commander.Comp.IsActive == active)
            return;

        commander.Comp.IsActive = active;

        if (!active)
            commander.Comp.SelectedEntities.Clear();

        _actions.SetToggled(commander.Comp.ToggleActionEntity, active);
        Dirty(commander);

        var ev = new RtsModeToggledEvent(active);
        RaiseLocalEvent(commander.Owner, ref ev);
    }

    /// <summary>
    /// Toggles RTS commander mode for the specified entity.
    /// </summary>
    public bool ToggleCommanderMode(Entity<RtsCommanderComponent> commander)
    {
        SetCommanderActive(commander, !commander.Comp.IsActive);
        return commander.Comp.IsActive;
    }

    /// <summary>
    /// Checks whether the commander is allowed to select or control the target unit.
    /// </summary>
    public bool CanControl(
        Entity<RtsCommanderComponent> commander,
        Entity<RtsControllableComponent> unit)
    {
        if (!commander.Comp.IsActive)
            return false;

        return commander.Comp.Faction == unit.Comp.Faction;
    }

    /// <summary>
    /// Checks whether the unit supports the specified RTS command prototype.
    /// </summary>
    public bool CanExecuteCommand(
        Entity<RtsControllableComponent> unit,
        ProtoId<RtsCommandPrototype> commandId)
    {
        if (!_proto.HasIndex(commandId))
            return false;

        return unit.Comp.AllowedCommands.Contains(commandId);
    }

    /// <summary>
    /// Validates target constraints defined in the command prototype.
    /// </summary>
    public bool IsValidTargetForCommand(
        Entity<RtsCommanderComponent> commander,
        ProtoId<RtsCommandPrototype> commandId,
        EntityUid? targetEntity)
    {
        if (!_proto.TryIndex(commandId, out var proto))
            return false;

        if (targetEntity == null)
            return proto.TargetType is RtsTargetType.None or RtsTargetType.Coordinates or RtsTargetType.Both;

        if (proto.TargetType is RtsTargetType.None or RtsTargetType.Coordinates)
            return false;

        if (TryComp<RtsControllableComponent>(targetEntity.Value, out var targetControllable))
        {
            var isFriendly = targetControllable.Faction == commander.Comp.Faction;
            if (isFriendly && !proto.AllowFriendlyTarget)
                return false;

            if (!isFriendly && !proto.AllowEnemyTarget)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Raises a local validation event allowing other systems to veto the order on this unit.
    /// </summary>
    public bool ValidateOrderEvent(
        EntityUid commander,
        EntityUid unit,
        ProtoId<RtsCommandPrototype> commandId,
        EntityUid? targetEntity)
    {
        var ev = new RtsValidateOrderEvent(commander, commandId, targetEntity);
        RaiseLocalEvent(unit, ref ev);
        return !ev.Cancelled;
    }
}
