using System.Numerics;
using AstraTerra.Astronomy;
using Xunit;

namespace AstraTerra.Tests.Astronomy;

public sealed class GlobeTransmissionTests
{
    private static readonly double SolarSlope = Math.Tan(NearBodyLight.SunAngularDiameterDeg * Math.PI / 360);

    // Caster radius and offset are in projected solar radii. The observer
    // looks along +Z and the caster can sit at any distance on that axis.
    private static double Transmission(double radius, double offset, double distance = 1)
    {
        var diameter = Math.Atan(radius * SolarSlope) * 360 / Math.PI;
        var moon = new NearBodyEntry("moon", "Moon", NearBodyKind.Moon, diameter, 0, 0, 0, 1,
            new NearBodyFace(0, [], 1));
        var forward = new SkyDirection(0, 0, 1);
        var caster = new NearBodyShadows(new PlacedNearBody(moon, forward, forward, 45, diameter, 0, distance));
        var point = new Vector3((float)(offset * distance * SolarSlope), 0, 0);
        return caster.GlobeTransmission(point, Vector3.UnitZ);
    }

    [Theory]
    [InlineData(2, 0, 0)]                 // total
    [InlineData(2, 1, 0)]                 // inner contact
    [InlineData(2, 3, 1)]                 // outer contact
    [InlineData(2, 2, .5533900813)]       // partial, larger caster
    [InlineData(1, 1, .6089977810)]       // equal discs separated by one radius
    [InlineData(.5, 0, .75)]              // concentric annular
    [InlineData(.5, .5, .75)]             // last point fully inside the sun
    [InlineData(.5, 1, .8883475203)]      // partial, smaller caster
    [InlineData(.01, 1, .9999501061)]     // tiny moon on the limb
    public void Transmitted_light_follows_the_uncovered_area(double radius, double offset, double expected)
    {
        Assert.Equal(expected, Transmission(radius, offset), 6);
    }

    [Fact]
    public void Tiny_projected_discs_keep_the_same_partial_eclipse()
    {
        Assert.Equal(Transmission(.5, 1), Transmission(.5, 1, 1e-24), 6);
    }
}
