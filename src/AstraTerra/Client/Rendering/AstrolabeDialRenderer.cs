using System.Runtime.CompilerServices;
using AstraTerra.Astronomy;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace AstraTerra.Client.Rendering;

/// <summary>Where the dial and the words under it go.</summary>
/// <param name="DialSize">Zero when the window is too small to draw a dial worth reading.</param>
public readonly record struct AstrolabeDialLayout(float CentreX, float Top, int DialSize, float TextTop)
{
    private const int SmallestDial = 120;

    /// <summary>
    /// Down the left side, which leaves the sky ahead, the instrument in hand and the map clear.
    /// </summary>
    /// <param name="reserve">Height kept free at the bottom, where the game draws the hotbar over anything.</param>
    public static AstrolabeDialLayout Fit(
        float frameWidth,
        float frameHeight,
        float textWidth,
        float textHeight,
        float margin,
        float reserve)
    {
        var room = frameHeight - (margin * 1.5f) - textHeight - reserve;
        var size = (int)Math.Min(room, Math.Min(frameHeight * 0.5f, frameWidth * 0.36f));
        if (size < SmallestDial)
        {
            size = 0;
        }

        return new AstrolabeDialLayout(
            margin + (Math.Max(size, textWidth) / 2f),
            margin,
            size,
            margin + (size == 0 ? 0f : size + (margin * 0.5f)));
    }
}

/// <summary>
/// Keeps the two painted layers of the dial and repaints each only when what it shows has moved.
/// </summary>
/// <remarks>
/// The plate changes when it is cut or carried a long way. The star map turns a quarter of a degree
/// in about a second at the default world speed, and that is as finely as the eye can see it move,
/// so holding the instrument up costs about one small repaint a second.
/// </remarks>
public sealed class AstrolabeDialRenderer(ICoreClientAPI api) : IDisposable
{
    private const double TurnStepDeg = 0.25;

    private int plateTexture;
    private int mapTexture;
    private object? plateKey;
    private object? mapKey;

    public void Render(
        AstrolabeDialLayout layout,
        double? plateLatitudeDeg,
        double engraved,
        double? observerLatitudeDeg,
        AstrolabeStarMap? map)
    {
        var size = layout.DialSize;
        if (size <= 0)
        {
            return;
        }

        var projection = plateLatitudeDeg is { } latitude ? new AstrolabeProjection(latitude) : null;
        var nextPlateKey = (size, plateLatitudeDeg, Math.Round(engraved, 2), Step(observerLatitudeDeg));
        if (!nextPlateKey.Equals(plateKey))
        {
            Paint(ref plateTexture, size, context => AstrolabeDialPainter.PaintPlate(
                context, size, projection, engraved, observerLatitudeDeg, GuiStyle.StandardFontName));
            plateKey = nextPlateKey;
        }

        Draw(plateTexture, layout, 1000f);
        if (projection is null || map is null)
        {
            return;
        }

        var nextMapKey = (size, projection.IsSouthern, Step(map.LocalSiderealDeg), Math.Floor(map.TotalDays), Identify(map));
        if (!nextMapKey.Equals(mapKey))
        {
            Paint(ref mapTexture, size, context => AstrolabeDialPainter.PaintStarMap(context, size, projection, map));
            mapKey = nextMapKey;
        }

        Draw(mapTexture, layout, 1000.5f);
    }

    public void Dispose()
    {
        Release(ref plateTexture);
        Release(ref mapTexture);
        plateKey = mapKey = null;
    }

    private static double? Step(double? degrees)
        => degrees is { } value ? Math.Round(value / TurnStepDeg) : null;

    /// <summary>
    /// The figures drawn, by identity: the planner hands over the same list of lines until the book
    /// changes, so an edited figure is a different one here even under the same name.
    /// </summary>
    private static int Identify(AstrolabeStarMap map)
    {
        var hash = new HashCode();
        hash.Add(map.Selected?.Kind);
        hash.Add(map.Selected?.SourceId);
        foreach (var target in map.Targets)
        {
            hash.Add(target.SourceId);
            hash.Add(RuntimeHelpers.GetHashCode(target.Figure));
        }

        return hash.ToHashCode();
    }

    private void Paint(ref int texture, int size, Action<Context> paint)
    {
        Release(ref texture);
        using var surface = new ImageSurface(Format.Argb32, size, size);
        using var context = new Context(surface);
        paint(context);
        surface.Flush();
        texture = api.Gui.LoadCairoTexture(surface, true);
    }

    private void Draw(int texture, AstrolabeDialLayout layout, float z)
    {
        if (texture != 0)
        {
            api.Render.Render2DTexture(
                texture,
                layout.CentreX - (layout.DialSize / 2f),
                layout.Top,
                layout.DialSize,
                layout.DialSize,
                z);
        }
    }

    private void Release(ref int texture)
    {
        if (texture != 0)
        {
            api.Render.GLDeleteTexture(texture);
            texture = 0;
        }
    }
}
