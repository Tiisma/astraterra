using AstraTerra.Astronomy;
using Xunit;

namespace AstraTerra.Tests.Astronomy;

/// <summary>
/// The dial has to agree with the words beside it, so these hold the drawing to the same altitude and
/// bearing arithmetic the readings use rather than to the projection's own formulas.
/// </summary>
public sealed class AstrolabeProjectionTests
{
    private const double Sidereal = 73.0;

    [Theory]
    [InlineData(45.0)]
    [InlineData(12.0)]
    [InlineData(78.0)]
    [InlineData(-33.0)]
    [InlineData(-70.0)]
    public void A_Star_Lies_Inside_An_Altitude_Circle_Exactly_When_It_Stands_Above_It(double latitude)
    {
        var projection = new AstrolabeProjection(latitude);
        for (var rightAscension = 0; rightAscension < 360; rightAscension += 15)
        {
            for (var declination = -80; declination <= 80; declination += 10)
            {
                var altitude = CelestialMath.ClassifyAltitudeDeg(rightAscension, declination, latitude, Sidereal);
                var point = projection.Project(new EquatorialCoordinates(rightAscension, declination), Sidereal);
                foreach (var ring in new[] { 0.0, 30.0, 60.0 })
                {
                    if (Math.Abs(altitude - ring) > 0.01)
                    {
                        Assert.Equal(altitude > ring, Inside(projection.AltitudeCircle(ring), point));
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(45.0)]
    [InlineData(-45.0)]
    public void The_Rim_Letters_Match_The_Bearings(double latitude)
    {
        var projection = new AstrolabeProjection(latitude);

        // On the celestial equator: crossing the meridian, then six hours to either side of it.
        Assert.Equal(projection.RimLetters[0], BearingOf(latitude, hourAngle: 0));
        var westering = projection.Project(new EquatorialCoordinates(Sidereal - 90, 0), Sidereal);
        Assert.Equal("W", projection.RimLetters[westering.X > 0 ? 1 : 3]);
        Assert.Equal("W", BearingOf(latitude, hourAngle: 90));

        static string BearingOf(double latitude, double hourAngle)
            => AstrolabeService.CompassPoint(CelestialMath.GetHorizontalCoordinates(
                Sidereal - hourAngle, 0, latitude, Sidereal).AzimuthDeg);
    }

    [Fact]
    public void The_Whole_Ecliptic_Is_On_The_Plate()
    {
        foreach (var projection in new[] { new AstrolabeProjection(45), new AstrolabeProjection(-45) })
        {
            for (var longitude = 0; longitude < 360; longitude += 5)
            {
                var position = CelestialMath.EclipticToEquatorial(longitude, 0, CelestialMath.MeanObliquityDeg);
                Assert.True(projection.Project(position, Sidereal).IsOnPlate);
            }
        }
    }

    [Fact]
    public void A_Star_Too_Far_South_Is_Brought_In_To_The_Edge_On_The_Same_Bearing()
    {
        var point = new AstrolabeProjection(45).Project(new EquatorialCoordinates(20, -60), Sidereal);
        var edge = point.ClampedToEdge();

        Assert.False(point.IsOnPlate);
        Assert.Equal(1.0, edge.Radius, 9);
        Assert.Equal(Math.Atan2(point.Y, point.X), Math.Atan2(edge.Y, edge.X), 9);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(90.0)]
    [InlineData(-90.0)]
    public void The_Equator_And_The_Poles_Still_Give_Circles_That_Can_Be_Drawn(double latitude)
    {
        var projection = new AstrolabeProjection(latitude);
        for (var altitude = 0; altitude < 90; altitude += 10)
        {
            var circle = projection.AltitudeCircle(altitude);
            Assert.True(double.IsFinite(circle.CentreY));
            Assert.InRange(circle.Radius, 0.0, 200.0);
        }

        var pole = projection.Project(new EquatorialCoordinates(0, latitude < 0 ? 90 : -90), Sidereal);
        Assert.True(double.IsFinite(pole.Radius));
    }

    [Fact]
    public void Another_Latitude_Has_Its_Own_Horizon_On_The_Same_Plate()
    {
        var projection = new AstrolabeProjection(45);
        Assert.Equal(projection.AltitudeCircle(0), projection.HorizonAt(45));

        // Walk north and more of the sky round the pole stays up: the horizon opens out below it.
        var north = projection.HorizonAt(55);
        var home = projection.HorizonAt(45);
        Assert.True(north.CentreY + north.Radius > home.CentreY + home.Radius);
    }

    private static bool Inside(PlateCircle circle, PlatePoint point)
        => Math.Sqrt((point.X * point.X) + Math.Pow(point.Y - circle.CentreY, 2)) < circle.Radius;
}
