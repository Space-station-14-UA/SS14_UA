using System.Numerics;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared._Mriya.StationScore;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;
using static Content.Client._Mriya.StationScore.UI.MRTerminalStyle;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. Window of the construction map: the station map on the left with the room you stand in outlined,
/// the panel of that room on the right. Follows you as you walk; a click on another room shows that one
/// until a click outside the rooms or a right click.
/// </summary>
public sealed class MRConstructionMapWindow : FancyWindow
{
    [Dependency] private IEntityManager _entMan = default!;

    public event Action? RefreshPressed;

    private readonly MRConstructionNavMapControl _map = new() { HorizontalExpand = true, VerticalExpand = true };
    private readonly MRRoomPanel _panel = new();

    private EntityUid? _tracked;
    private MRConstructionMapBoundUserInterfaceState? _state;
    private readonly Dictionary<Vector2i, int> _roomByTile = new();
    private int? _shownRoom = -1;
    private int? _clickedRoom;

    public MRConstructionMapWindow()
    {
        IoCManager.InjectDependencies(this);
        _map.TileClicked += tile =>
        {
            _clickedRoom = tile is { } pos && _roomByTile.TryGetValue(pos, out var index) ? index : null;
            UpdateRoom();
        };
        MinSize = new Vector2(700, 450);
        SetSize = new Vector2(1000, 650);

        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        _panel.Margin = new Thickness(8);
        scroll.AddChild(_panel);

        var refresh = new Button
        {
            Text = Loc.GetString("mr-construction-map-refresh"),
            StyleClasses = { StyleClass.ButtonSquare },
            Margin = new Thickness(8),
        };
        refresh.OnPressed += _ => RefreshPressed?.Invoke();

        var side = VBox(0);
        side.MinWidth = 320;
        side.AddChild(scroll);
        side.AddChild(refresh);

        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        root.AddChild(_map);
        root.AddChild(Divider(true));
        root.AddChild(side);
        ContentsContainer.AddChild(root);
    }

    /// <summary>
    /// MR. The map item: its place tells which room you are in, and it is marked on the map.
    /// </summary>
    public void Track(EntityUid map)
    {
        _tracked = map;
        _map.TrackedCoordinates.Add(new EntityCoordinates(map, Vector2.Zero), (true, Color.Cyan));
    }

    public void UpdateState(MRConstructionMapBoundUserInterfaceState state)
    {
        _state = state;
        _map.MapUid = _entMan.GetEntity(state.Grid);
        _map.ForceNavMapUpdate();

        _roomByTile.Clear();
        for (var i = 0; i < state.Rooms.Count; i++)
        {
            foreach (var pos in state.Rooms[i].Tiles)
            {
                _roomByTile[pos] = i;
            }
        }

        _map.RoomLabels = _entMan.System<MRRoomViewSystem>().RoomLabels(state);
        _shownRoom = -1; // MR. New data: redraw the panel.
        _clickedRoom = null;
        UpdateRoom();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        UpdateRoom();
    }

    /// <summary>
    /// MR. Finds the room under the map item and shows it when it changed.
    /// </summary>
    private void UpdateRoom()
    {
        if (_state == null)
            return;

        if (_state.Grid == null)
        {
            if (_shownRoom != null)
                _panel.ShowMessage(Loc.GetString("mr-construction-map-no-station"));
            _shownRoom = null;
            return;
        }

        var room = _clickedRoom;
        if (room == null
            && _tracked is { } tracked
            && _map.MapUid is { } grid
            && _entMan.TryGetComponent<MapGridComponent>(grid, out var gridComp))
        {
            var world = _entMan.System<TransformSystem>().GetMapCoordinates(tracked);
            var tile = _entMan.System<MapSystem>().WorldToTile(grid, gridComp, world.Position);
            if (_roomByTile.TryGetValue(tile, out var index))
                room = index;
        }

        if (room == _shownRoom)
            return;

        _shownRoom = room;
        if (room is { } i)
        {
            _map.HighlightFloor = _state.Rooms[i].Tiles;
            _map.HighlightWalls = _state.Rooms[i].Walls;
            _panel.ShowRoom(_state.Settings, _state.Rooms[i].Room);
        }
        else
        {
            _map.HighlightFloor = new();
            _map.HighlightWalls = new();
            _panel.ShowMessage(Loc.GetString("mr-construction-map-outside"));
        }
    }
}
