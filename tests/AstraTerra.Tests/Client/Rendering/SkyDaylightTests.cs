using AstraTerra.Astronomy;
using AstraTerra.Client.Rendering;
using Xunit;

namespace AstraTerra.Tests.Client.Rendering;

public sealed class SkyDaylightTests
{
    [Fact]
    public void Planetshine_Lights_The_Ground_But_Not_The_Sky()
    {
        // Midnight under a full giant: the ground is lit, the sky behind the bodies stays black.
        var night = new NearBodyIllumination(0.5, 0.0);

        Assert.Equal(0.5f, NearBodyLightController.Combine(0.05f, night), 5);
        Assert.Equal(0.05f, NearBodyLightController.SkyStrength(0.05f, night), 5);
    }

    [Fact]
    public void The_Eclipse_Still_Darkens_The_Sky()
    {
        var eclipse = new NearBodyIllumination(0.0, 1.0);

        Assert.True(NearBodyLightController.SkyStrength(1f, eclipse) < 0.1f);
    }

    [Fact]
    public void The_Calendar_Is_Used_Until_The_Sky_Is_Known()
    {
        Assert.Equal(0.6, SkyDaylight.Choose(0.6, float.NaN), 6);
        Assert.Equal(0.05, SkyDaylight.Choose(0.6, 0.05f), 6);
        Assert.Equal(1.0, SkyDaylight.Choose(1.4, float.NaN), 6);
    }

    [Fact]
    public void The_Observer_Sky_Is_Unknown_Before_The_First_Update()
    {
        Assert.True(float.IsNaN(new NearBodyLightController().ObserverSkyLight));
    }
}
