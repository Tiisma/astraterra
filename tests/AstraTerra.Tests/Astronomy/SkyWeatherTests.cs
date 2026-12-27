using AstraTerra.Astronomy;
using Xunit;

namespace AstraTerra.Tests.Astronomy;

public sealed class SkyWeatherTests
{
    [Fact]
    public void Clear_Weather_Hides_Nothing_And_Overcast_Or_Haze_Hides_Most()
    {
        Assert.Equal(0.0, SkyWeather.WeatherVeil(0.0, 1.0));
        Assert.Equal(SkyWeather.CloudVeil, SkyWeather.WeatherVeil(1.0, 1.0), 6);
        Assert.Equal(SkyWeather.FogVeilMax, SkyWeather.WeatherVeil(0.0, 20.0), 6);
        Assert.True(SkyWeather.WeatherVeil(1.0, 20.0) > SkyWeather.CloudVeil);
        Assert.True(SkyWeather.WeatherVeil(1.0, 20.0) < 1.0);
    }

    [Fact]
    public void A_Dust_Storm_Hides_The_Whole_Sky()
    {
        // A sandstorm: a fog density of 35, which the game divides by 1000, over a clear-weather fog
        // of 0.00125.
        var veil = SkyWeather.WeatherFogVeil(0.035, 0.0);
        var air = new SkyAir(0.0, 0.1, 28.0, veil);

        Assert.Equal(1.0, veil, 6);
        Assert.Equal(0f, SkyWeather.FogOpacity(air));
    }

    [Fact]
    public void Clear_Weather_Fog_Hides_Nothing_Whatever_The_View_Distance()
    {
        Assert.Equal(0.0, SkyWeather.WeatherFogVeil(0.0, 0.0), 6);
        Assert.Equal(1f, SkyWeather.FogOpacity(SkyAir.ClearNight));
    }

    [Fact]
    public void A_Light_Mist_Hides_Part_Of_The_Sky()
    {
        // A fog density of 3 over the clear-weather fog.
        var veil = SkyWeather.WeatherFogVeil(0.003, 0.0);

        Assert.InRange(veil, 0.3, 0.4);
        Assert.InRange(SkyWeather.FogOpacity(new SkyAir(0.0, 0.0, 3.4, veil)), 0.6f, 0.7f);
    }

    [Fact]
    public void A_Clear_Sky_Lets_All_Planetshine_Through_And_Overcast_Very_Little()
    {
        Assert.Equal(1.0, SkyWeather.PlanetshineWeatherShare(0.0, 1.0), 6);
        Assert.Equal(1.0 - SkyWeather.CloudVeil, SkyWeather.PlanetshineWeatherShare(1.0, 1.0), 6);
        Assert.True(SkyWeather.PlanetshineWeatherShare(1.0, 20.0) < SkyWeather.PlanetshineWeatherShare(1.0, 1.0));
    }

    [Fact]
    public void The_Planetshine_Share_Is_Clamped_And_Starts_At_One()
    {
        var controller = new NearBodyLightController();

        Assert.Equal(1f, controller.PlanetshineWeatherShare);
        controller.SetPlanetshineWeatherShare(-3.0);
        Assert.Equal(0f, controller.PlanetshineWeatherShare);
        controller.SetPlanetshineWeatherShare(0.2);
        Assert.Equal(0.2f, controller.PlanetshineWeatherShare, 5);
    }

    [Fact]
    public void Dimmed_Planetshine_Gives_A_Darker_Night()
    {
        // A night with a full giant: vanilla's own night light is low, planetshine carries it.
        var clear = NearBodyLightController.Combine(0.05f, new NearBodyIllumination(0.5, 0.0));
        var overcast = NearBodyLightController.Combine(0.05f, new NearBodyIllumination(0.5 * 0.15, 0.0));

        Assert.Equal(0.5f, clear, 5);
        Assert.Equal(0.075f, overcast, 5);
    }
}
