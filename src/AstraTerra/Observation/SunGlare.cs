namespace AstraTerra.Observation;

/// <summary>The instruments that can dazzle. The naked eye never does.</summary>
public enum GlareInstrument
{
    None,
    BrassTelescope,
    PrecisionTelescope,
    Sextant
}

/// <summary>
/// How one instrument dazzles: how long the sun must stay in view before it starts, how long it
/// takes to reach its worst, how bad that worst is, and how long it lingers once the eye is off it.
/// </summary>
public readonly record struct GlareProfile(
    double OnsetDelaySeconds,
    double RampSeconds,
    double MaxOpacity,
    double PersistSeconds);

/// <summary>One profile per instrument.</summary>
public static class SunGlareProfiles
{
    /// <summary>A telescope gathers light: it dazzles fast and almost whites the view out.</summary>
    public static readonly GlareProfile BrassTelescope = new(0.3, 1.0, 0.92, 4.0);

    /// <summary>More glass, more light: faster still, fully white, and slower to clear.</summary>
    public static readonly GlareProfile PrecisionTelescope = new(0.2, 0.7, 1.0, 6.0);

    /// <summary>No magnification: slow to dazzle, and only a veil.</summary>
    public static readonly GlareProfile Sextant = new(3.0, 2.0, 0.6, 2.0);

    public static GlareProfile? For(GlareInstrument instrument) => instrument switch
    {
        GlareInstrument.BrassTelescope => BrassTelescope,
        GlareInstrument.PrecisionTelescope => PrecisionTelescope,
        GlareInstrument.Sextant => Sextant,
        _ => null
    };
}

/// <summary>How strong the sun is to an eye behind an instrument, from 0 (harmless) to 1.</summary>
public static class SunGlareLight
{
    /// <summary>A sun this low is reddened and dimmed by the air: no glare at all.</summary>
    public const double NoGlareBelowAltitudeDeg = 3.0;

    /// <summary>Above this the sun is at full strength.</summary>
    public const double FullGlareAboveAltitudeDeg = 15.0;

    /// <summary>
    /// How far off a sight line the sun may stand and still dazzle through a sextant's small
    /// telescope.
    /// </summary>
    public const double SextantToleranceDeg = 2.0;

    /// <summary>The sun's own radius, so a field that only clips its edge still counts.</summary>
    public const double SunRadiusDeg = 0.27;

    /// <summary>0 below 3°, 1 above 15°, a smooth rise in between.</summary>
    public static double AltitudeFactor(double altitudeDeg)
    {
        var t = (altitudeDeg - NoGlareBelowAltitudeDeg) / (FullGlareAboveAltitudeDeg - NoGlareBelowAltitudeDeg);
        t = Math.Clamp(t, 0.0, 1.0);
        return t * t * (3.0 - (2.0 * t));
    }

    /// <summary>
    /// The game's cloud density is 0 for a clear sky and 1 for overcast or haze (thinner patterns
    /// go below 0). An overcast sky hides the sun's disc; a clear one does not.
    /// </summary>
    public static double CloudFactor(double cloudDensity) => Math.Clamp(1.0 - cloudDensity, 0.0, 1.0);

    /// <summary>What a covering body leaves of the sun: 1 with no eclipse, 0 at totality.</summary>
    public static double EclipseFactor(double solarObscuration) => Math.Clamp(1.0 - solarObscuration, 0.0, 1.0);

    /// <summary>The three together, 0 to 1.</summary>
    public static double Strength(double altitudeDeg, double cloudDensity, double solarObscuration)
        => AltitudeFactor(altitudeDeg) * CloudFactor(cloudDensity) * EclipseFactor(solarObscuration);

    /// <summary>
    /// Whether the sun is in view: inside the telescope's field, or on the sextant's sight line.
    /// </summary>
    /// <param name="angleFromSightDeg">Angle between where the eye looks and the sun's centre.</param>
    /// <param name="fieldHalfAngleDeg">Half the telescope's visible field; ignored for the sextant.</param>
    public static bool InView(GlareInstrument instrument, double angleFromSightDeg, double fieldHalfAngleDeg)
        => instrument switch
        {
            GlareInstrument.BrassTelescope or GlareInstrument.PrecisionTelescope
                => angleFromSightDeg <= fieldHalfAngleDeg + SunRadiusDeg,
            GlareInstrument.Sextant => angleFromSightDeg <= SextantToleranceDeg,
            _ => false
        };

    /// <summary>
    /// A unit world direction from an azimuth (clockwise from north, north is -Z) and an altitude,
    /// the inverse of <see cref="AstraTerra.Astronomy.SkyBodyModel.FromWorldDirection"/>.
    /// </summary>
    public static (double X, double Y, double Z) Direction(double azimuthDeg, double altitudeDeg)
    {
        var azimuth = azimuthDeg * Math.PI / 180.0;
        var altitude = altitudeDeg * Math.PI / 180.0;
        var horizontal = Math.Cos(altitude);
        return (horizontal * Math.Sin(azimuth), Math.Sin(altitude), -horizontal * Math.Cos(azimuth));
    }

    /// <summary>The angle in degrees between two unit directions.</summary>
    public static double AngleBetweenDeg((double X, double Y, double Z) a, (double X, double Y, double Z) b)
    {
        var cosine = (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
        return Math.Acos(Math.Clamp(cosine, -1.0, 1.0)) * 180.0 / Math.PI;
    }

    /// <summary>
    /// The smaller angle from the sun to either of a sextant's two sight lines: straight ahead
    /// through the clear half, and <see cref="SextantSight.ArmDeg"/> higher off the index mirror.
    /// Both show the sun to the eye, so either can dazzle it.
    /// </summary>
    public static double SextantAngleFromSightDeg(
        (double X, double Y, double Z) sun,
        double azimuthDeg,
        double directAltitudeDeg,
        SextantSight sight)
    {
        var direct = AngleBetweenDeg(sun, Direction(azimuthDeg, directAltitudeDeg));
        if (sight.ArmDeg <= 0.0)
        {
            return direct;
        }

        var mirror = AngleBetweenDeg(sun, Direction(azimuthDeg, sight.MirrorAltitudeDeg(directAltitudeDeg)));
        return Math.Min(direct, mirror);
    }

    /// <summary>
    /// Whether the sextant's shade stops the dazzle. Any tinted glass swung between the mirrors
    /// does; the clear position does not.
    /// </summary>
    public static bool SextantShadeProtects(SextantShade shade) => shade != SextantShade.Clear;
}

/// <summary>
/// The dazzle of one eye over time. Fed every frame with how strong the sun in view is (0 when it
/// is not in view, or when smoked glass is fitted), it says how white the view is and how dark the
/// spot left behind is. Client only; nothing is saved or sent.
/// </summary>
public sealed class SunGlareState
{
    /// <summary>The share of the lingering time during which the white fades out.</summary>
    public const double WhiteFadeShare = 0.5;

    /// <summary>How dark the spot left behind is, relative to how white the view got.</summary>
    public const double AfterimageShare = 0.5;

    private double exposureSeconds;
    private double awaySeconds;
    private double peak;
    private double persistSeconds;

    /// <summary>How white the view is, 0 to 1.</summary>
    public double White { get; private set; }

    /// <summary>How dark the spot left behind is, 0 to 1.</summary>
    public double Afterimage { get; private set; }

    public bool IsClear => White <= 0.0 && Afterimage <= 0.0;

    public void Update(double deltaSeconds, GlareProfile profile, double strength)
    {
        if (deltaSeconds <= 0.0)
        {
            return;
        }

        if (strength > 0.0)
        {
            exposureSeconds += deltaSeconds;
            awaySeconds = 0.0;
            persistSeconds = profile.PersistSeconds;
            var ramp = profile.RampSeconds <= 0.0
                ? 1.0
                : Math.Clamp((exposureSeconds - profile.OnsetDelaySeconds) / profile.RampSeconds, 0.0, 1.0);
            var target = profile.MaxOpacity * Math.Clamp(strength, 0.0, 1.0) * ramp;
            White = Math.Max(target, FadedWhite(White, deltaSeconds));
            peak = Math.Max(peak, White);
            Afterimage = 0.0;
            return;
        }

        exposureSeconds = 0.0;
        if (peak <= 0.0)
        {
            White = FadedWhite(White, deltaSeconds);
            Afterimage = 0.0;
            return;
        }

        awaySeconds += deltaSeconds;
        White = FadedWhite(White, deltaSeconds);
        var linger = Math.Max(0.001, persistSeconds);
        Afterimage = peak * AfterimageShare * Math.Clamp(1.0 - (awaySeconds / linger), 0.0, 1.0);
        if (awaySeconds >= linger)
        {
            peak = 0.0;
            Afterimage = 0.0;
        }
    }

    /// <summary>Clears everything at once, for when the instrument is put away.</summary>
    public void Reset()
    {
        exposureSeconds = 0.0;
        awaySeconds = 0.0;
        peak = 0.0;
        White = 0.0;
        Afterimage = 0.0;
    }

    private double FadedWhite(double white, double deltaSeconds)
    {
        if (white <= 0.0)
        {
            return 0.0;
        }

        var fadeSeconds = Math.Max(0.001, persistSeconds * WhiteFadeShare);
        var perSecond = Math.Max(peak, white) / fadeSeconds;
        return Math.Max(0.0, white - (perSecond * deltaSeconds));
    }
}
