using AstraTerra.Astronomy;
using Vintagestory.API.Client;

namespace AstraTerra.Client.Rendering;

/// <summary>Reads the weather above the player off the game.</summary>
public static class SkyAirReader
{
    /// <summary>The air above the player this frame.</summary>
    /// <remarks>
    /// The fog is read against the client's own base fog rather than as a number, because the scale
    /// the weather writes it on is the game's business and the base is what clear weather looks like
    /// on this client.
    /// </remarks>
    public static SkyAir Read(ICoreClientAPI api)
    {
        var daylight = SkyDaylight.Read(api);
        var ambient = api.Ambient;
        var baseFog = ambient.Base?.FogDensity?.Value ?? 0f;
        var baseFogMin = ambient.Base?.FogMin?.Value ?? 0f;
        var fogRatio = baseFog > 1e-6f ? ambient.BlendedFogDensity / baseFog : 1.0;
        var weatherFog = SkyWeather.WeatherFogVeil(
            ambient.BlendedFogDensity - baseFog,
            ambient.BlendedFogMin - baseFogMin);
        return new SkyAir(daylight, ambient.BlendedCloudDensity, fogRatio, weatherFog);
    }
}
