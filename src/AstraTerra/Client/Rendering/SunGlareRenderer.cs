using AstraTerra.Astronomy;
using AstraTerra.Items;
using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace AstraTerra.Client.Rendering;

/// <summary>
/// Dazzles the player who looks at the sun through a hand-held telescope or a sextant.
/// </summary>
/// <remarks>
/// <para>
/// Client only: nothing is sent to the server and nothing is saved. The server only decides whether
/// the dazzle exists at all (<see cref="SunGlarePolicy"/>). A telescope with smoked glass fitted
/// (<see cref="SunFilter"/>) and a Solar Sextant with its sun filter engaged prevent glare. The mounted
/// deep-sky telescope is not covered.
/// </para>
/// <para>
/// The sun's strength follows its altitude, the game's cloud density and, on a moon world, how much
/// of it the giant covers (<see cref="SunGlareLight"/>). The sky must be open above the player, the
/// same test the sextant uses.
/// </para>
/// </remarks>
public sealed class SunGlareRenderer : IRenderer
{
    /// <summary>Above everything else on screen, the telescope mask and title included.</summary>
    private const float GlareZ = 1001f;
    private const float AfterimageZ = 1002f;

    /// <summary>How much of the scope's window the telescope's mask leaves clear (see <see cref="TelescopeScopeRenderer"/>).</summary>
    private const double ScopeClearFraction = 0.86 * 0.90;

    /// <summary>The dark spot left behind, as a share of the screen's smaller side.</summary>
    private const float AfterimageSizeFraction = 0.28f;

    private readonly ICoreClientAPI api;
    private readonly System.Func<double, double, double> solarObscurationAt;
    private readonly SunGlareState state = new();
    private LoadedTexture whiteTexture;
    private LoadedTexture spotTexture;
    private double[]? cachedViewMatrix;
    private double[]? cachedProjectionMatrix;
    private GlareProfile lastProfile = SunGlareProfiles.BrassTelescope;

    /// <param name="solarObscurationAt">How much of the sun a near body covers at (x, z), 0 to 1.</param>
    public SunGlareRenderer(ICoreClientAPI api, System.Func<double, double, double>? solarObscurationAt = null)
    {
        this.api = api;
        this.solarObscurationAt = solarObscurationAt ?? ((_, _) => 0.0);
        whiteTexture = new LoadedTexture(api) { Width = 1, Height = 1 };
        spotTexture = new LoadedTexture(api) { Width = 1, Height = 1 };
    }

    public double RenderOrder => 1.01;

    public int RenderRange => 9999;

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (stage == EnumRenderStage.Opaque)
        {
            CacheCameraMatrices();
            return;
        }

        if (stage != EnumRenderStage.Ortho)
        {
            return;
        }

        if (!SunGlarePolicy.ServerEnabled)
        {
            state.Reset();
            return;
        }

        var stack = api.World.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        var instrument = HeldInstrumentInUse(stack);
        var profile = SunGlareProfiles.For(instrument);
        if (profile is not null)
        {
            lastProfile = profile.Value;
        }

        var strength = instrument == GlareInstrument.None || IsProtected(instrument, stack)
            ? 0.0
            : SunStrengthInView(instrument);
        state.Update(deltaTime, lastProfile, strength);
        if (state.IsClear)
        {
            return;
        }

        Draw();
    }

    public void Dispose()
    {
        DeleteTexture(whiteTexture);
        DeleteTexture(spotTexture);
    }

    /// <summary>
    /// The instrument in the active hand, if it is raised to the eye right now. Looking through the
    /// mounted deep-sky telescope does not count, even with a telescope in hand.
    /// </summary>
    public static GlareInstrument HeldInstrumentInUse(ItemStack? stack)
    {
        switch (stack?.Collectible)
        {
            case ItemPrecisionTelescope when TelescopeScopeState.IsScoped && !TelescopeScopeState.IsMounted:
                return GlareInstrument.PrecisionTelescope;
            case ItemTelescope when TelescopeScopeState.IsScoped && !TelescopeScopeState.IsMounted:
                return GlareInstrument.BrassTelescope;
            case ItemSextant when SextantReadingState.IsSighting:
                return GlareInstrument.Sextant;
            default:
                return GlareInstrument.None;
        }
    }

    private static bool IsProtected(GlareInstrument instrument, ItemStack? stack)
        => instrument == GlareInstrument.Sextant
            ? SunGlareLight.SextantShadeProtects(SextantReadingState.Shade)
            : SunFilter.IsFitted(stack);

    private double SunStrengthInView(GlareInstrument instrument)
    {
        if (cachedViewMatrix is null || cachedProjectionMatrix is null || !SkyExposure.CanSeeSky(api))
        {
            return 0.0;
        }

        var calendar = api.World.Calendar;
        var position = api.World.Player.Entity.Pos;
        var sun = calendar.GetSunPosition(position.XYZ, calendar.TotalDays);
        var length = Math.Sqrt((sun.X * sun.X) + (sun.Y * sun.Y) + (sun.Z * sun.Z));
        if (length <= 1e-9)
        {
            return 0.0;
        }

        var sunX = sun.X / length;
        var sunY = sun.Y / length;
        var sunZ = sun.Z / length;
        var altitudeDeg = Math.Asin(Math.Clamp(sunY, -1.0, 1.0)) * GameMath.RAD2DEG;
        if (altitudeDeg <= SunGlareLight.NoGlareBelowAltitudeDeg)
        {
            return 0.0;
        }

        // The view matrix's third row is the camera's backward axis in world space.
        var forwardX = -cachedViewMatrix[2];
        var forwardY = -cachedViewMatrix[6];
        var forwardZ = -cachedViewMatrix[10];
        var forwardLength = Math.Sqrt((forwardX * forwardX) + (forwardY * forwardY) + (forwardZ * forwardZ));
        if (forwardLength <= 1e-9)
        {
            return 0.0;
        }

        double angleDeg;
        if (instrument == GlareInstrument.Sextant)
        {
            // The sextant's camera takes turns between its two sight lines, one frame each, so
            // this frame's camera is not a steady guide. The azimuth is the same for both; the
            // direct altitude is the player's own pitch, as the sight controller reads it.
            var azimuthDeg = CelestialMath.NormalizeDegrees(Math.Atan2(forwardX, -forwardZ) * GameMath.RAD2DEG);
            var directAltitudeDeg = SkyBodyModel.GetCameraAltitudeDeg(position.Pitch);
            angleDeg = SunGlareLight.SextantAngleFromSightDeg(
                (sunX, sunY, sunZ),
                azimuthDeg,
                directAltitudeDeg,
                SextantReadingState.Sight);
        }
        else
        {
            var cosine = ((forwardX * sunX) + (forwardY * sunY) + (forwardZ * sunZ)) / forwardLength;
            angleDeg = Math.Acos(Math.Clamp(cosine, -1.0, 1.0)) * GameMath.RAD2DEG;
        }

        if (!SunGlareLight.InView(instrument, angleDeg, FieldHalfAngleDeg()))
        {
            return 0.0;
        }

        return SunGlareLight.Strength(
            altitudeDeg,
            api.Ambient.BlendedCloudDensity,
            solarObscurationAt(position.X, position.Z));
    }

    /// <summary>Half the angle the telescope's clear window covers, from the current projection.</summary>
    private double FieldHalfAngleDeg()
    {
        var focal = cachedProjectionMatrix![5];
        if (focal <= 1e-9)
        {
            return 0.0;
        }

        var frameWidth = Math.Max(1, api.Render.FrameWidth);
        var frameHeight = Math.Max(1, api.Render.FrameHeight);
        var windowShareOfHalfHeight = ScopeClearFraction * Math.Min(frameWidth, frameHeight) / frameHeight;
        return Math.Atan(windowShareOfHalfHeight / focal) * GameMath.RAD2DEG;
    }

    private void Draw()
    {
        var frameWidth = api.Render.FrameWidth;
        var frameHeight = api.Render.FrameHeight;
        EnsureTextures();

        if (state.White > 0.0 && whiteTexture.TextureId != 0)
        {
            api.Render.Render2DTexture(
                whiteTexture.TextureId,
                0,
                0,
                frameWidth,
                frameHeight,
                GlareZ,
                new Vec4f(1f, 1f, 0.97f, (float)state.White));
        }

        if (state.Afterimage > 0.0 && spotTexture.TextureId != 0)
        {
            var size = Math.Min(frameWidth, frameHeight) * AfterimageSizeFraction;
            api.Render.Render2DTexture(
                spotTexture.TextureId,
                (frameWidth - size) / 2f,
                (frameHeight - size) / 2f,
                size,
                size,
                AfterimageZ,
                new Vec4f(1f, 1f, 1f, (float)state.Afterimage));
        }
    }

    private void EnsureTextures()
    {
        if (whiteTexture.TextureId == 0)
        {
            whiteTexture.Width = 1;
            whiteTexture.Height = 1;
            api.Render.LoadOrUpdateTextureFromRgba([ColorUtil.ColorFromRgba(255, 255, 255, 255)], false, 0, ref whiteTexture);
        }

        if (spotTexture.TextureId == 0)
        {
            const int size = 64;
            spotTexture.Width = size;
            spotTexture.Height = size;
            api.Render.LoadOrUpdateTextureFromRgba(BuildSpot(size), true, 0, ref spotTexture);
        }
    }

    /// <summary>A soft dark disc, densest at its centre: what a dazzled eye keeps seeing.</summary>
    private static int[] BuildSpot(int size)
    {
        var pixels = new int[size * size];
        var centre = size / 2f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = (x + 0.5f - centre) / centre;
                var dy = (y + 0.5f - centre) / centre;
                var r = MathF.Sqrt((dx * dx) + (dy * dy));
                var falloff = Math.Clamp(1f - r, 0f, 1f);
                var alpha = (int)(falloff * falloff * 255f);
                pixels[(y * size) + x] = ColorUtil.ColorFromRgba(12, 8, 24, alpha);
            }
        }

        return pixels;
    }

    private void CacheCameraMatrices()
    {
        var view = api.Render.CameraMatrixOriginf;
        var projection = api.Render.CurrentProjectionMatrix;
        if (view is null || view.Length < 16 || projection is null || projection.Length < 16)
        {
            return;
        }

        cachedViewMatrix ??= new double[16];
        cachedProjectionMatrix ??= new double[16];
        for (var i = 0; i < 16; i++)
        {
            cachedViewMatrix[i] = view[i];
            cachedProjectionMatrix[i] = projection[i];
        }
    }

    private void DeleteTexture(LoadedTexture texture)
    {
        if (texture.TextureId == 0)
        {
            return;
        }

        try
        {
            api.Render.GLDeleteTexture(texture.TextureId);
        }
        catch (Exception exception)
        {
            api.Logger.Warning("AstraTerra could not delete a sun glare texture during cleanup: {0}", exception.Message);
        }

        texture.TextureId = 0;
    }
}

/// <summary>
/// Darkens the view through a hand-held telescope fitted with smoked glass: the sun becomes safe
/// to look at, and the night sky all but disappears until the glass is taken off.
/// </summary>
/// <remarks>
/// Drawn under the telescope's mask, so it stays legible. It does not depend on
/// <see cref="SunGlarePolicy"/>: the glass is a real object in the player's hands.
/// </remarks>
public sealed class SunFilterShadeRenderer : IRenderer
{
    /// <summary>How much light the smoked glass stops.</summary>
    public const float ShadeOpacity = 0.85f;

    private const float ShadeZ = 997f;

    private readonly ICoreClientAPI api;
    private LoadedTexture blackTexture;

    public SunFilterShadeRenderer(ICoreClientAPI api)
    {
        this.api = api;
        blackTexture = new LoadedTexture(api) { Width = 1, Height = 1 };
    }

    public double RenderOrder => 0.975;

    public int RenderRange => 9999;

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        var stack = api.World.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack;
        var instrument = SunGlareRenderer.HeldInstrumentInUse(stack);
        if (!SunFilter.IsFitted(stack) || instrument is GlareInstrument.None or GlareInstrument.Sextant)
        {
            return;
        }

        if (blackTexture.TextureId == 0)
        {
            api.Render.LoadOrUpdateTextureFromRgba([ColorUtil.ColorFromRgba(0, 0, 0, 255)], false, 0, ref blackTexture);
        }

        if (blackTexture.TextureId != 0)
        {
            api.Render.Render2DTexture(
                blackTexture.TextureId,
                0,
                0,
                api.Render.FrameWidth,
                api.Render.FrameHeight,
                ShadeZ,
                new Vec4f(1f, 1f, 1f, ShadeOpacity));
        }
    }

    public void Dispose()
    {
        if (blackTexture.TextureId == 0)
        {
            return;
        }

        try
        {
            api.Render.GLDeleteTexture(blackTexture.TextureId);
        }
        catch (Exception exception)
        {
            api.Logger.Warning("AstraTerra could not delete the smoked glass texture during cleanup: {0}", exception.Message);
        }

        blackTexture.TextureId = 0;
    }
}
