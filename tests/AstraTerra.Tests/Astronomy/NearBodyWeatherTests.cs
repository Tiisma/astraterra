using System.Numerics;
using AstraTerra.Astronomy;
using Xunit;

namespace AstraTerra.Tests.Astronomy;

public sealed class NearBodyWeatherTests
{
    private static readonly NearBodyFace Face = new NearBodyFace(1, [-1], 1)
        .WithWeather(.8f, .55f, .48f, .34f, 14, .125, .99, -27, 36, 18, .7f, .2f, .1f);

    [Fact]
    public void Weather_uses_calendar_time_and_converts_the_saved_storm_to_map_coordinates()
    {
        var weather = Face.Weather!;
        var (jets, vortex) = weather.At(0);
        Assert.Equal(14, jets.X);
        Assert.Equal(0, jets.Y);
        Assert.Equal(.99f, vortex.X);
        Assert.Equal(.65f, vortex.Y, 6);
        Assert.Equal(.05f, vortex.Z, 6);
        Assert.Equal(.05f, vortex.W, 6);
        Assert.Equal(.03375f, weather.At(1).Vortex.X, 6);
        Assert.Equal(.125f, weather.At(1).Jets.Y);
        Assert.NotEqual(jets.Z, weather.At(1).Jets.Z);
        var atOne = weather.At(1);
        _ = weather.At(60000);
        Assert.Equal(atOne, weather.At(1));
        Assert.Equal(.875f, weather.At(-1).Jets.Y);
        Assert.Equal(weather.At(-1), (weather with { WindTurnsPerDay = -.125 }).At(1));
    }

    [Fact]
    public void Weather_never_accumulates_unbounded_shader_coordinates()
    {
        foreach (var day in new[] { -1000000.33, 500000.5, 12345678.99 })
        {
            var (jets, vortex) = Face.Weather!.At(day);
            Assert.InRange(jets.Y, 0, 1);
            Assert.InRange(vortex.X, 0, 1);
            Assert.Equal(1, jets.Z * jets.Z + jets.W * jets.W, 5);
        }
    }

    private static NearBodyShadows At(float z, NearBodyKind kind)
    {
        var diameter = Math.Atan(.1 / z) * 360 / Math.PI;
        var entry = new NearBodyEntry("test", "test", kind, diameter, 0, 0, 0, 1, Face);
        return new NearBodyShadows(new PlacedNearBody(entry, new(0,0,1), new(0,0,1), 60, diameter, 1, z));
    }

    [Fact]
    public void Reflected_light_depends_on_the_moons_view_of_the_giant_and_its_distance()
    {
        var parent = At(1, NearBodyKind.ParentPlanet);
        var near = At(.7f, NearBodyKind.Moon);
        var far = At(.4f, NearBodyKind.Moon);
        var full = MoonPlanetshine.At(parent, near, -Vector3.UnitZ);
        var half = MoonPlanetshine.At(parent, near, Vector3.UnitX);
        Assert.Equal(Vector3.UnitZ, new Vector3(full.X, full.Y, full.Z));
        Assert.InRange(full.W, .12f, .14f);
        Assert.Equal(full.W / 2, MoonPlanetshine.At(parent, far, -Vector3.UnitZ).W, 6);
        Assert.Equal(full.W / MathF.Sqrt(MathF.PI), half.W, 6);
        Assert.Equal(Vector4.Zero, MoonPlanetshine.At(parent, near, Vector3.UnitZ));
        Assert.Equal(Vector4.Zero, MoonPlanetshine.At(parent, parent, -Vector3.UnitZ));
        Assert.Equal(Vector4.Zero, MoonPlanetshine.At(parent, At(1, NearBodyKind.Moon), Vector3.UnitZ));
    }

    [Fact]
    public void Per_frame_weather_and_moon_light_are_allocation_free()
    {
        var weather = Face.Weather!;
        var parent = At(1, NearBodyKind.ParentPlanet);
        var moon = At(.7f, NearBodyKind.Moon);
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            weather.At(i * .05);
            MoonPlanetshine.At(parent, moon, Vector3.UnitX);
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
    }
}
