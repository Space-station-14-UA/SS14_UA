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

        _map.RoomLabels = RoomLabels(state);
        _shownRoom = -1; // MR. New data: redraw the panel.
        _clickedRoom = null;
        UpdateRoom();
    }

    // MR. Label colours: a room type in gold like the outline, a corridor in a cool grey-blue, content in white.
    private static readonly Color TypeLabel = Color.FromHex("#FFD479");
    private static readonly Color CorridorLabel = Color.FromHex("#9DB7CF");
    private static readonly Color ContentLabel = Color.FromHex("#E6E6E6");

    /// <summary>
    /// MR. Names the score gave to rooms without a beacon: their type, "corridor" or their content.
    /// Rooms with a beacon already have the beacon's label; plain rooms get none.
    /// </summary>
    private static List<(Vector2i, string, Color)> RoomLabels(MRConstructionMapBoundUserInterfaceState state)
    {
        var labels = new List<(Vector2i, string, Color)>();
        foreach (var map in state.Rooms)
        {
            var room = map.Room;
            if (room.BeaconText != null || room.TypeSource == MRRoomTypeSource.Beacon || map.Tiles.Count == 0)
                continue;

            Color color;
            if (MRRoomView.TypeWins(room))
                color = TypeLabel;
            else if (room.Corridor)
                color = CorridorLabel;
            else if (room.CategoryRecognized && room.Category != null)
                color = ContentLabel;
            else
                continue;

            if (MRRoomView.Name(room) is { } name)
                labels.Add((Middle(map.Tiles), name, color));
        }

        return labels;
    }

    /// <summary>
    /// MR. The room's tile nearest to its centre, so the label is inside even in an L-shaped room.
    /// </summary>
    private static Vector2i Middle(List<Vector2i> tiles)
    {
        var centre = Vector2.Zero;
        foreach (var tile in tiles)
        {
            centre += tile;
        }

        centre /= tiles.Count;
        var best = tiles[0];
        var bestDistance = float.MaxValue;
        foreach (var tile in tiles)
        {
            var distance = (tile - centre).LengthSquared();
            if (distance >= bestDistance)
                continue;

            best = tile;
            bestDistance = distance;
        }

        return best;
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
