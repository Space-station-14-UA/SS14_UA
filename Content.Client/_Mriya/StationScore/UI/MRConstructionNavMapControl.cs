using System.Numerics;
using Content.Client.Pinpointer.UI;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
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
    /// in the middle of the room. Beacon rooms are named by the map's own beacon labels.
    /// </summary>
    public List<(Vector2i Tile, string Text, Color Color)> RoomLabels = new();

    public MRConstructionNavMapControl()
    {
        // MR. The outline goes under the beacon labels, over the walls.
        PostWallDrawingAction += DrawHighlight;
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

        if (RoomLabels.Count == 0 || WorldRange <= 0f || !EntManager.TryGetComponent<MapGridComponent>(MapUid, out var grid))
            return;

        // MR. The same size and backing as the beacon labels.
        var fontSize = (int) Math.Round(1 / WorldRange * DefaultDisplayedRange * UIScale * 8, 0);
        if (fontSize < 1)
            return;

        var font = new VectorFont(_cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Bold.ttf"), fontSize);
        var offset = GetOffset();
        var buffer = new Vector2(5f, 3f);
        foreach (var (tile, text, color) in RoomLabels)
        {
            var position = new Vector2(tile.X + 0.5f, tile.Y + 0.5f) * grid.TileSize - offset;
            position = ScalePosition(position with { Y = -position.Y });
            var size = handle.GetDimensions(font, text, 1f);
            handle.DrawRect(new UIBox2(position - size / 2 - buffer, position + size / 2 + buffer), BackgroundColor);
            handle.DrawString(font, position - size / 2, text, color);
        }
    }

    private UIBox2 TileBox(Vector2i pos, ushort tileSize, Vector2 offset)
    {
        // MR. The same corners as the map's own region overlays.
        var topLeft = ScalePosition(new Vector2(pos.X, -pos.Y - tileSize) - new Vector2(offset.X, -offset.Y));
        var bottomRight = ScalePosition(new Vector2(pos.X + tileSize, -pos.Y) - new Vector2(offset.X, -offset.Y));
        return new UIBox2(topLeft, bottomRight);
    }
}
