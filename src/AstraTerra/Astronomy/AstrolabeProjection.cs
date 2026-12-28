namespace AstraTerra.Astronomy;

/// <summary>A point on the plate: x to the right, y down, 1 at the edge of the plate.</summary>
public readonly record struct PlatePoint(double X, double Y)
{
    public double Radius => Math.Sqrt((X * X) + (Y * Y));

    public bool IsOnPlate => Radius <= 1.0;

    /// <summary>The same direction from the pole, brought in to the edge if it lies beyond it.</summary>
    public PlatePoint ClampedToEdge() => IsOnPlate ? this : new PlatePoint(X / Radius, Y / Radius);
}

/// <summary>A circle on the plate, always on the meridian.</summary>
public readonly record struct PlateCircle(double CentreY, double Radius);

/// <summary>
/// The stereographic projection an astrolabe is engraved in: the pole at the centre, the meridian
/// up the middle, and every circle on the sky still a circle on the brass.
/// </summary>
/// <remarks>
/// The plate is laid out from the pole that is up where it was cut, so the sky turns on it the way
/// it turns overhead: clockwise with south at the top for a northern plate, anticlockwise with north
/// at the top for a southern one. A plate cut on the equator is laid out as a northern one.
/// </remarks>
public sealed class AstrolabeProjection
{
    /// <summary>
    /// How far past the celestial equator the plate reaches. A traditional one stops at the tropic,
    /// 23.4 degrees; this goes a little further so a wanderer straying from the ecliptic stays on it.
    /// </summary>
    public const double EdgeDeclinationDeg = -30.0;

    /// <summary>
    /// The opposite pole projects to infinity, and so does the horizon of a plate cut on the
    /// equator. Nothing this close to either is on the plate, so stopping short changes no picture.
    /// </summary>
    private const double SmallestDenominator = 0.01;

    private static readonly double EdgeRadius = PolarRadius(EdgeDeclinationDeg);

    private readonly double hemisphere;

    public AstrolabeProjection(double plateLatitudeDeg)
    {
        PlateLatitudeDeg = plateLatitudeDeg;
        hemisphere = plateLatitudeDeg < 0 ? -1.0 : 1.0;
    }

    public double PlateLatitudeDeg { get; }

    public bool IsSouthern => hemisphere < 0;

    /// <summary>What is written at the top, right, bottom and left of the rim.</summary>
    public IReadOnlyList<string> RimLetters => IsSouthern ? ["N", "E", "S", "W"] : ["S", "W", "N", "E"];

    public PlatePoint Project(EquatorialCoordinates position, double localSiderealDeg)
    {
        var hourAngle = (localSiderealDeg - position.RightAscensionDeg) * Math.PI / 180.0;
        var radius = PolarRadius(Math.Max(-85.0, position.DeclinationDeg * hemisphere)) / EdgeRadius;
        return new PlatePoint(
            hemisphere * radius * Math.Sin(hourAngle),
            -radius * Math.Cos(hourAngle));
    }

    /// <summary>The circle of one altitude over the plate's own latitude. Zero is its horizon.</summary>
    public PlateCircle AltitudeCircle(double altitudeDeg) => AltitudeCircle(altitudeDeg, PlateLatitudeDeg);

    /// <summary>
    /// The horizon of somewhere else, on this plate. That is what shows an observer how far they
    /// have carried it.
    /// </summary>
    public PlateCircle HorizonAt(double latitudeDeg) => AltitudeCircle(0.0, latitudeDeg);

    /// <summary>A circle of constant declination, centred on the pole.</summary>
    public PlateCircle DeclinationCircle(double declinationDeg)
        => new(0.0, PolarRadius(declinationDeg * hemisphere) / EdgeRadius);

    private PlateCircle AltitudeCircle(double altitudeDeg, double latitudeDeg)
    {
        var latitude = latitudeDeg * hemisphere * Math.PI / 180.0;
        var altitude = altitudeDeg * Math.PI / 180.0;
        var denominator = Math.Sin(latitude) + Math.Sin(altitude);
        if (Math.Abs(denominator) < SmallestDenominator)
        {
            denominator = denominator < 0 ? -SmallestDenominator : SmallestDenominator;
        }

        return new PlateCircle(
            -Math.Cos(latitude) / denominator / EdgeRadius,
            Math.Abs(Math.Cos(altitude) / denominator) / EdgeRadius);
    }

    private static double PolarRadius(double declinationDeg)
        => Math.Tan((90.0 - declinationDeg) / 2.0 * Math.PI / 180.0);
}
