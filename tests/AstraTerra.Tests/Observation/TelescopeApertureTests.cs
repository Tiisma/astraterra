using System.Numerics;
using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class TelescopeApertureTests
{
    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1080, 1920)]
    [InlineData(3441, 1441)]
    [InlineData(3840, 2160)]
    [InlineData(320, 240)]
    public void SkyIncludesTheEntireFeatherAndFilterMargin(int width, int height)
    {
        var lens = new TelescopeAperture(width, height);
        var scale = lens.SkyScale(lens, godRays: false);
        var radius = Math.Min(width, height) * .86f * .5f * .90f;
        Assert.Equal(radius, lens.Radius);
        var outer = radius + Math.Max(2f, radius * .01f);
        var x = width * .5f / scale.X;
        var y = height * .5f / scale.Y;
        Assert.Equal(x, y, .001f);
        Assert.True(x >= outer + 15.99f);
        Assert.True(scale.LengthSquared() > 1f); // Frame corners are outside the padded lens.
    }

    [Fact]
    public void MissingOrStaleMasksAndLongRangeLightShaftsKeepTheWholeSky()
    {
        var lens = new TelescopeAperture(1920, 1080);
        Assert.Equal(Vector2.Zero, lens.SkyScale(default, false));
        Assert.Equal(Vector2.Zero, lens.SkyScale(new(2560, 1080), false));
        Assert.Equal(Vector2.Zero, lens.SkyScale(new(1920, 1200), false));
        Assert.Equal(Vector2.Zero, lens.SkyScale(lens, true));
        Assert.Equal(Vector2.Zero, default(TelescopeAperture).SkyScale(default, false));
    }
}
