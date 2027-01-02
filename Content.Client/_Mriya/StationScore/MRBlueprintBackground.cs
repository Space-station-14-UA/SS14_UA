using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Mriya.StationScore;

/// <summary>
/// MR. Dark blue background with a grid, like an old blueprint. Children are drawn on top of it.
/// </summary>
public sealed class MRBlueprintBackground : PanelContainer
{
    // MR. Grid step in UI units: thin lines every cell, brighter lines every 5 cells.
    private const float Cell = 16f;
    private const int MajorEvery = 5;

    private static readonly Color Paper = Color.FromHex("#0E2240");
    private static readonly Color MinorLine = Color.FromHex("#1C3A66");
    private static readonly Color MajorLine = Color.FromHex("#2D5A94");

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = PixelSize;
        handle.DrawRect(PixelSizeBox, Paper);

        var step = Cell * UIScale;
        var index = 0;
        for (var x = 0f; x <= size.X; x += step, index++)
        {
            handle.DrawLine(new(x, 0), new(x, size.Y), index % MajorEvery == 0 ? MajorLine : MinorLine);
        }

        index = 0;
        for (var y = 0f; y <= size.Y; y += step, index++)
        {
            handle.DrawLine(new(0, y), new(size.X, y), index % MajorEvery == 0 ? MajorLine : MinorLine);
        }
    }
}
