using System.Numerics;
using Content.Client.Pinpointer.UI;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Content.Shared.Pinpointer;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.Map.Components;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. Station map that outlines one room: its walls and doors in gold over the usual green walls,
/// and a faint gold on its floor. A click (not a drag) tells which tile was clicked.
/// </summary>
public sealed class MRConstructionNavMapControl : NavMapControl
{
    // MR. Gold stands out against the green walls and the dark green floor of the station map.
    private static readonly Color OutlineColor = Color.FromHex("#FFC53D");
    private static readonly Color FloorColor = Color.FromHex("#FFC53D").WithAlpha(0.18f);

    [Dependency] private IResourceCache _cache = default!;

    public List<Vector2i> HighlightWalls = new();
    public List<Vector2i> HighlightFloor = new();

    /// <summary>
    /// MR. Left click on a tile of the grid; right click gives null.
    /// </summary>
    public event Action<Vector2i?>? TileClicked;

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function == EngineKeyFunctions.UIRightClick)
        {
            TileClicked?.Invoke(null);
            return;
        }

        if (args.Function != EngineKeyFunctions.UIClick
            || MinimapScale == 0f
            || (StartDragPosition - args.PointerLocation.Position).Length() > MinDragDistance
            || !EntManager.TryGetComponent<MapGridComponent>(MapUid, out var grid))
            return;

        // MR. The same conversion as the map's own click on a blip, but to the grid's local tiles.
        var local = args.PointerLocation.Position - GlobalPixelPosition;
        var unscaled = (local - MidPointVector) / MinimapScale;
        var position = new Vector2(unscaled.X, -unscaled.Y) + GetOffset();
        TileClicked?.Invoke(new Vector2i((int) MathF.Floor(position.X / grid.TileSize), (int) MathF.Floor(position.Y / grid.TileSize)));
    }

    /// <summary>
    /// MR. Names of rooms without a beacon (what the score calls them: corridor, type, content), at a tile
    /// in the middle of the room. Beacon rooms are named by their beacon labels.
    /// </summary>
    public List<(Vector2i Tile, string Text, Color Color)> RoomLabels = new();

    public MRConstructionNavMapControl()
    {
        // MR. The outline goes under the labels, over the walls.
        PostWallDrawingAction += DrawHighlight;

        // MR. This map draws the beacon labels itself, together with the room names, moving the ones that
        // would cover each other. The usual beacon labels are switched off and their checkbox hidden.
        var toggle = Loc.GetString("navmap-toggle-beacons");
        foreach (var child in Descendants(this))
        {
            if (child is not CheckBox box || box.Text != toggle)
                continue;

            box.Pressed = false;
            box.Visible = false;
        }
    }

    private static IEnumerable<Control> Descendants(Control control)
    {
        foreach (var child in control.Children)
        {
            yield return child;
            foreach (var inner in Descendants(child))
            {
                yield return inner;
            }
        }
    }

    private void DrawHighlight(DrawingHandleScreen handle)
    {
        if (!EntManager.TryGetComponent<MapGridComponent>(MapUid, out var grid))
            return;

        var offset = GetOffset();
        foreach (var pos in HighlightFloor)
        {
            handle.DrawRect(TileBox(pos, grid.TileSize, offset), FloorColor);
        }

        foreach (var pos in HighlightWalls)
        {
            handle.DrawRect(TileBox(pos, grid.TileSize, offset), OutlineColor);
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (WorldRange <= 0f || !EntManager.TryGetComponent<MapGridComponent>(MapUid, out var grid))
            return;

        // MR. A bit smaller than the usual beacon labels: the outpost is small and its rooms are too.
        var fontSize = (int) Math.Round(1 / WorldRange * DefaultDisplayedRange * UIScale * 7, 0);
        if (fontSize < 1)
            return;

        var labels = new List<(Vector2 Position, string Text, Color Color)>();
        if (EntManager.TryGetComponent<NavMapComponent>(MapUid, out var navMap))
        {
            foreach (var beacon in navMap.Beacons.Values)
            {
                labels.Add((beacon.Position, beacon.Text, beacon.Color));
            }
        }

        foreach (var (tile, text, color) in RoomLabels)
        {
            labels.Add((new Vector2(tile.X + 0.5f, tile.Y + 0.5f) * grid.TileSize, text, color));
        }

        var font = new VectorFont(_cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Bold.ttf"), fontSize);
        var offset = GetOffset();
        var buffer = new Vector2(3f, 1f);
        var placed = new List<UIBox2>();
        foreach (var (world, text, color) in labels)
        {
            var position = world - offset;
            position = ScalePosition(position with { Y = -position.Y });
            var size = handle.GetDimensions(font, text, 1f);
            var box = Place(placed, position, size / 2 + buffer);
            placed.Add(box);
            handle.DrawRect(box, BackgroundColor);
            handle.DrawString(font, box.Center - size / 2, text, color);
        }
    }

    /// <summary>
    /// MR. A label box at its spot, or moved up or down by its height (then sideways) until it covers
    /// no label placed before. If every spot is taken, the one covering the least.
    /// </summary>
    private static UIBox2 Place(List<UIBox2> placed, Vector2 centre, Vector2 half)
    {
        var step = half.Y * 2f + 1f;
        var best = UIBox2.FromDimensions(centre - half, half * 2);
        var bestCover = float.MaxValue;
        foreach (var shift in Shifts)
        {
            var box = UIBox2.FromDimensions(centre - half + new Vector2(shift.X * half.X, shift.Y * step), half * 2);
            var cover = 0f;
            foreach (var other in placed)
            {
                var width = MathF.Min(box.Right, other.Right) - MathF.Max(box.Left, other.Left);
                var height = MathF.Min(box.Bottom, other.Bottom) - MathF.Max(box.Top, other.Top);
                if (width > 0f && height > 0f)
                    cover += width * height;
            }

            if (cover <= 0f)
                return box;

            if (cover < bestCover)
            {
                best = box;
                bestCover = cover;
            }
        }

        return best;
    }

    // MR. Tried in order: in place, one line up or down, two lines, then half a label sideways.
    private static readonly Vector2[] Shifts =
    [
        new(0, 0), new(0, -1), new(0, 1), new(0, -2), new(0, 2),
        new(-1, 0), new(1, 0), new(-1, -1), new(1, 1), new(-1, 1), new(1, -1),
    ];

    private UIBox2 TileBox(Vector2i pos, ushort tileSize, Vector2 offset)
    {
        // MR. The same corners as the map's own region overlays.
        var topLeft = ScalePosition(new Vector2(pos.X, -pos.Y - tileSize) - new Vector2(offset.X, -offset.Y));
        var bottomRight = ScalePosition(new Vector2(pos.X + tileSize, -pos.Y) - new Vector2(offset.X, -offset.Y));
        return new UIBox2(topLeft, bottomRight);
    }
}
