using System.Numerics;
using AstraTerra.Astronomy;
using AstraTerra.Client.Rendering;
using Xunit;

namespace AstraTerra.Tests.Astronomy;

public sealed class NearBodyShadowTests
{
    private static readonly NearBodyFace Disc = new(2, [-1, -1, -1, -1], 1);
    private static readonly NearBodyFace Ringed = Disc.WithRing(Disc, .3, .49, .2, 1.25, 2.5, 2, .75, .2, 0);
    private static readonly SkyDirection Forward = new(0, 0, 1);
    private static readonly SkyDirection Sun = new(0, 0, -1);

    private static PlacedNearBody Planet(NearBodyFace face)
        => new(new NearBodyEntry("planet", "Parent", NearBodyKind.ParentPlanet, 12, 0, 0, 0, 1, face),
            Forward, Sun, 30, 12, 1);

    private static PlacedNearBody Moon(double distance, SkyDirection direction)
        => new(new NearBodyEntry("moon", "Sibling", NearBodyKind.Moon, 2, 0, 0, 0, 1, Disc),
            direction, Sun, 30, 2, 1, distance);

    [Fact]
    public void Ring_and_globe_cast_shadows_in_both_directions()
    {
        var giant = new NearBodyShadows(Planet(Ringed));
        var point = giant.Surface(0, .4f);
        Vector3 RayTo(float radius) =>
            Vector3.Normalize(giant.Center + radius * giant.Radius * giant.Major - point);
        Assert.Equal(.25, giant.RingTransmission(point, RayTo(1.6f)), 5);
        Assert.Equal(1, giant.RingTransmission(point, RayTo(2))); // division
        Assert.Equal(1, giant.RingTransmission(point, RayTo(1.1f)));
        Assert.Equal(1, giant.RingTransmission(point, -RayTo(1.6f)));
        var ringPoint = giant.Center + 1.6f * giant.Radius * giant.Major;
        Assert.Equal(0, giant.Sunlight(ringPoint, -giant.Major, [], true));
        Assert.Equal(1, giant.Sunlight(ringPoint, giant.Major, [], true));
    }

    [Fact]
    public void Sibling_casts_a_moving_shadow_and_enters_the_giants_umbra()
    {
        var planet = Planet(Disc);
        var body = new NearBodyShadows(planet);
        var near = new NearBodyShadows(Moon(.6, Forward));
        var far = new NearBodyShadows(Moon(1.4, Forward));
        var point = body.Surface(0, 0);
        Assert.Equal(0, body.Sunlight(point, -Vector3.UnitZ, [near], false));
        Assert.Equal(1, body.Sunlight(point, -Vector3.UnitZ, [far], false));
        Assert.Equal(0, far.Sunlight(far.Surface(0, 0), -Vector3.UnitZ, [body], false));
        Assert.Equal(1, far.Sunlight(far.Surface(0, 0), Vector3.UnitX, [body], false));

        var mesh = NearBodyMeshBuilder.Build([planet], 40, 1, casters: [body, near]);
        var middle = mesh.VerticesCount / 2;
        Assert.InRange((int)mesh.Rgba[middle * 4], 0, 16);
        Assert.Equal(255, mesh.Rgba[middle * 4 + 3]);
        Assert.True(mesh.Rgba[(middle + 12) * 4] > 190);
    }

    [Fact]
    public void Daytime_silhouette_still_blocks_the_solar_disc()
    {
        var transit = Moon(.7, Sun) with { IlluminatedFraction = 0 };
        var mesh = NearBodyMeshBuilder.Build([transit], 40, 1, daylight: 1);
        Assert.Equal(255, mesh.Rgba[4 * (mesh.VerticesCount / 2) + 3]);
        Assert.Equal(0, mesh.Rgba[3]);
    }

    [Fact]
    public void A_moon_in_front_of_a_ring_cuts_the_arc_but_a_moon_behind_does_not()
    {
        var planet = Planet(Ringed);
        var body = new NearBodyShadows(planet);
        var ray = Vector3.Normalize(Vector3.UnitZ + body.Major * (body.Radius * 1.5625f));
        byte[] Ring(double distance)
        {
            var moon = Moon(distance, new SkyDirection(ray.X, ray.Y, ray.Z));
            var mesh = NearBodyMeshBuilder.BuildRing(planet, 40, [body, new NearBodyShadows(moon)]);
            Assert.All(mesh.Indices.Take(mesh.IndicesCount), i => Assert.InRange(i, 0, mesh.VerticesCount - 1));
            return mesh.Rgba;
        }
        var front = Ring(.55);
        var behind = Ring(1.5);
        // First spoke, eight radial segments into the annulus.
        Assert.Equal(0, front[8 * 4 + 3]);
        Assert.InRange((int)behind[8 * 4 + 3], 190, 192);
        Assert.Equal(0, behind[(192 * 33 + 8) * 4 + 3]); // far arc behind globe
        Assert.True(behind[(64 * 33 + 8) * 4 + 3] > 0);
    }

    [Fact]
    public void Lighting_samples_partial_ring_and_sibling_eclipses_without_counting_the_hole()
    {
        var parent = Planet(Ringed).Body;
        var placed = NearBodyRenderModel.Place(parent, 0, 35, 0, Sun)!;
        var body = new NearBodyShadows(placed);
        var moon = parent with { Kind = NearBodyKind.Moon, Id = "moon", HourAngleDeg = 32, Face = Disc, AngularDiameterDeg = 1 };
        var source = new NearBodyLightSource(12, 0, 0, 1)
        {
            EclipseGeometry = new NearBodyCatalog(1, true, [parent, moon])
        };
        double At(double radius)
        {
            var ray = Vector3.Normalize(body.Center + (float)radius * body.Radius * body.Major);
            return NearBodyLightController.IlluminationFor(source, 35, 0, 0, 360, 24,
                new SkyDirection(ray.X, ray.Y, ray.Z)).SolarObscuration;
        }
        Assert.Equal(1, At(0));
        Assert.Equal(0, At(1.12));
        Assert.InRange(At(1.6), .70, .76);
        Assert.Equal(0, At(2.7));
        var sight = NearBodyRenderModel.Place(moon, 0, 35, 0, Sun)!;
        Assert.Equal(1, NearBodyLightController.IlluminationFor(source, 35, 0, 0, 360, 24, sight.Direction).SolarObscuration);
    }
}
