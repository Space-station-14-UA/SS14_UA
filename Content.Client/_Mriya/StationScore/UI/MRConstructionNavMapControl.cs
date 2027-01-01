using System.Numerics;
using Content.Client.Pinpointer.UI;
using Robust.Client.Graphics;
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

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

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

    private UIBox2 TileBox(Vector2i pos, ushort tileSize, Vector2 offset)
    {
        // MR. The same corners as the map's own region overlays.
        var topLeft = ScalePosition(new Vector2(pos.X, -pos.Y - tileSize) - new Vector2(offset.X, -offset.Y));
        var bottomRight = ScalePosition(new Vector2(pos.X + tileSize, -pos.Y) - new Vector2(offset.X, -offset.Y));
        return new UIBox2(topLeft, bottomRight);
    }
}
