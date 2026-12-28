using AstraTerra.Astronomy;
using Cairo;
using Vintagestory.API.Client;

namespace AstraTerra.Client.Rendering;

/// <summary>
/// Leads the eye from the dial to the sky: an arrow round the middle of the view until the target is
/// near it, and a ring on the target itself once it is on screen.
/// </summary>
public sealed class AstrolabeSkyArrowRenderer(ICoreClientAPI api) : IDisposable
{
    /// <summary>How far out the arrow sits, as a share of the window's height. Clear of the dial and the hotbar.</summary>
    private const float ArrowRadius = 0.2f;

    private const double ArrowSize = 44.0;
    private const double RingSize = 48.0;

    /// <summary>The distance at which the constellation overlay places the stars it draws over.</summary>
    private const double SkyDistance = 40.0;

    private readonly double[] view = new double[16];
    private readonly double[] projection = new double[16];
    private bool hasCamera;
    private int arrowTexture;
    private int ringTexture;

    /// <summary>The camera is only the world's own during the world passes, so it is kept for the interface pass.</summary>
    public void CaptureCamera()
    {
        var currentView = api.Render.CameraMatrixOriginf;
        var currentProjection = api.Render.CurrentProjectionMatrix;
        hasCamera = currentView is { Length: >= 16 } && currentProjection is { Length: >= 16 };
        if (!hasCamera)
        {
            return;
        }

        for (var i = 0; i < 16; i++)
        {
            view[i] = currentView![i];
            projection[i] = currentProjection![i];
        }
    }

    public void Render(double azimuthDeg, double altitudeDeg)
    {
        if (!hasCamera)
        {
            return;
        }

        var direction = SkyProjection.GetWorldDirection(azimuthDeg, altitudeDeg);
        var entity = api.World.Player.Entity;
        var pointer = SkyPointer.Aim(
            (
                direction.X * SkyDistance,
                (direction.Y * SkyDistance) + entity.LocalEyePos.Y - ((entity.Pos.Y - api.World.SeaLevel) / 10000.0),
                direction.Z * SkyDistance),
            view,
            projection,
            api.Render.FrameWidth,
            api.Render.FrameHeight);

        // Under the dial and its words, which stay readable when the target passes behind them.
        const float z = 990f;
        if (pointer.InView)
        {
            var size = (int)GuiElement.scaled(RingSize);
            Paint(ref ringTexture, size, AstrolabeDialPainter.PaintSkyRing);
            api.Render.Render2DTexture(ringTexture, pointer.X - (size / 2f), pointer.Y - (size / 2f), size, size, z);
        }

        var radius = api.Render.FrameHeight * ArrowRadius;
        if (pointer.CentreDistance > radius)
        {
            var size = (int)GuiElement.scaled(ArrowSize);
            Paint(ref arrowTexture, size, AstrolabeDialPainter.PaintSkyArrow);
            api.Render.GlPushMatrix();
            api.Render.GlTranslate(
                (api.Render.FrameWidth / 2f) + (pointer.TurnX * radius),
                (api.Render.FrameHeight / 2f) + (pointer.TurnY * radius),
                z);
            api.Render.GlRotate(pointer.TurnDeg, 0f, 0f, 1f);
            api.Render.Render2DTexture(arrowTexture, -size / 2f, -size / 2f, size, size, 0f);
            api.Render.GlPopMatrix();
        }
    }

    public void Dispose()
    {
        Release(ref arrowTexture);
        Release(ref ringTexture);
    }

    /// <summary>Painted once and stretched after that, so changing the interface scale costs nothing.</summary>
    private void Paint(ref int texture, int size, Action<Context, int> paint)
    {
        if (texture != 0)
        {
            return;
        }

        using var surface = new ImageSurface(Format.Argb32, size, size);
        using var context = new Context(surface);
        paint(context, size);
        surface.Flush();
        texture = api.Gui.LoadCairoTexture(surface, true);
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
