using System.Linq;
using System.Text;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Chat.Managers;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared._Mriya.StationScore;
using Content.Shared.Atmos;
using Content.Shared.Doors.Components;
using Content.Shared.Fluids.Components;
using Content.Shared.Light.Components;
using Content.Shared.Maps;
using Content.Shared.Pinpointer;
using Content.Shared.Stacks;
using Content.Shared.Station.Components;
using Content.Shared.Whitelist;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Construction terminal: buttons of the window and sending it the state.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    private void OnChooseDirection(Entity<MRStationScoreConsoleComponent> ent, ref MRConstructionChooseDirectionMessage args)
    {
        if (_station.GetOwningStation(ent) is not { } station)
            return;

        if (_progress.TryChooseDirection(station, args.Actor, ent, args.Direction))
            RecalculateAndRefresh(station);
    }

    private void OnClaimReward(Entity<MRStationScoreConsoleComponent> ent, ref MRConstructionClaimRewardMessage args)
    {
        if (_station.GetOwningStation(ent) is { } station
            && _progress.TryClaimRewards(station, args.Actor, ent))
            RecalculateAndRefresh(station);
    }

    private void OnPickOption(Entity<MRStationScoreConsoleComponent> ent, ref MRConstructionPickOptionMessage args)
    {
        if (_station.GetOwningStation(ent) is { } station
            && _progress.TryPickOption(station, args.Actor, ent, args.Option))
            RecalculateAndRefresh(station);
    }

    /// <summary>
    /// MR. After any console button the score and tasks are recalculated at once, so the crew sees the result without pressing «Перерахувати».
    /// </summary>
    private void RecalculateAndRefresh(EntityUid station)
    {
        if (TryComp<MRStationScoreComponent>(station, out var comp))
            Recalculate((station, comp));

        RefreshConsoles(station);
    }

    private void OnConsoleOpened(Entity<MRStationScoreConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateConsole(ent);
    }

    private void OnConsoleRefresh(Entity<MRStationScoreConsoleComponent> ent, ref MRStationScoreRefreshMessage args)
    {
        if (_station.GetOwningStation(ent) is { } station
            && TryComp<MRStationScoreComponent>(station, out var comp)
            && _timing.CurTime >= comp.NextManualRefresh)
        {
            Recalculate((station, comp));
            comp.NextManualRefresh = _timing.CurTime + _proto.Index(comp.Config).ManualRefreshCooldown;
            UpdateConsoles(station);
            return;
        }

        UpdateConsole(ent);
    }

    /// <summary>
    /// MR. Sends the current state to all open terminals of the station.
    /// </summary>
    public void RefreshConsoles(EntityUid station)
    {
        UpdateConsoles(station);
    }

    private void UpdateConsoles(EntityUid station)
    {
        var query = EntityQueryEnumerator<MRStationScoreConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_station.GetOwningStation(uid) == station)
                UpdateConsole((uid, comp));
        }
    }

    private void UpdateConsole(Entity<MRStationScoreConsoleComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, MRStationScoreUiKey.Key))
            return;

        MRStationScoreBoundUserInterfaceState state;
        if (_station.GetOwningStation(ent) is { } station
            && TryComp<MRStationScoreComponent>(station, out var comp))
        {
            if (comp.LastResult == null)
                Recalculate((station, comp));

            state = comp.LastResult!;
            var ev = new MRStationScoreUiStateEvent(state);
            RaiseLocalEvent(station, ref ev);
        }
        else
        {
            state = new MRStationScoreBoundUserInterfaceState { HasStation = false };
        }

        _ui.SetUiState(ent.Owner, MRStationScoreUiKey.Key, state);
    }
}
