using Content.Shared._Mriya.StationScore;

namespace Content.Server._Mriya.StationScore;

/// <summary>
/// MR. Construction map: opening it recalculates the station (so the player sees right away whether a change
/// helped), later calculations update open maps. The refresh button has the terminal's cooldown.
/// </summary>
public sealed partial class MRStationScoreSystem
{
    private void OnMapOpened(Entity<MRConstructionMapComponent> ent, ref BoundUIOpenedEvent args)
    {
        RefreshMap(ent);
    }

    private void OnMapRefresh(Entity<MRConstructionMapComponent> ent, ref MRConstructionMapRefreshMessage args)
    {
        RefreshMap(ent);
    }

    private void RefreshMap(Entity<MRConstructionMapComponent> ent)
    {
        if (_station.GetOwningStation(ent) is { } station
            && TryComp<MRStationScoreComponent>(station, out var comp)
            && _timing.CurTime >= comp.NextManualRefresh)
        {
            comp.NextManualRefresh = _timing.CurTime + _proto.Index(comp.Config).ManualRefreshCooldown;
            Recalculate((station, comp)); // MR. Updates every open map, this one too.
            return;
        }

        UpdateMap(ent);
    }

    private void UpdateMaps(Entity<MRStationScoreComponent> station)
    {
        var query = EntityQueryEnumerator<MRConstructionMapComponent>();
        while (query.MoveNext(out var uid, out var map))
        {
            if (_ui.IsUiOpen(uid, MRConstructionMapUiKey.Key) && _station.GetOwningStation(uid) == station.Owner)
                UpdateMap((uid, map));
        }
    }

    private void UpdateMap(Entity<MRConstructionMapComponent> ent)
    {
        var state = new MRConstructionMapBoundUserInterfaceState();
        var grid = Transform(ent).GridUid;
        if (grid != null
            && _station.GetOwningStation(ent) is { } station
            && TryComp<MRStationScoreComponent>(station, out var comp)
            && comp.LastResult is { } result)
        {
            state.Grid = GetNetEntity(grid);
            state.Settings = new MRStationScoreBoundUserInterfaceState
            {
                HasStation = true,
                AirBonus = result.AirBonus,
                MaxDecorBonus = result.MaxDecorBonus,
                MaxCorridorBonus = result.MaxCorridorBonus,
                BrightBonus = result.BrightBonus,
                BrightFactor = result.BrightFactor,
            };

            foreach (var shape in comp.RoomShapes)
            {
                if (shape.Grid != grid)
                    continue;

                state.Rooms.Add(new MRMapRoomData { Tiles = shape.Tiles, Walls = shape.Walls, Room = shape.Data });
            }
        }

        _ui.SetUiState(ent.Owner, MRConstructionMapUiKey.Key, state);
    }
}
