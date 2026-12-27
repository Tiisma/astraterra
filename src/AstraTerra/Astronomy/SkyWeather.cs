namespace AstraTerra.Astronomy;

/// <summary>
/// What the weather is doing above the observer this frame: how bright the sky is, how cloudy, and
/// how much thicker the fog is than the client's clear-weather fog.
/// </summary>
/// <param name="Daylight">The sky's own brightness, 0 at night and 1 at full day.</param>
/// <param name="CloudDensity">The blended cloud density the weather hands the ambient manager.</param>
/// <param name="FogRatio">
/// The blended fog density as a multiple of the client's base fog density. One in clear weather;
/// haze and mist push it well past ten.
/// </param>
/// <param name="WeatherFog">
/// How much of the sky the weather's own fog hides, 0 to 1, by the rule the game's sky shaders use
/// (<see cref="SkyWeather.WeatherFogVeil"/>). A dust storm is almost nothing but fog, and this is
/// what hides the stars in one.
/// </param>
public readonly record struct SkyAir(double Daylight, double CloudDensity, double FogRatio, double WeatherFog = 0.0)
{
    /// <summary>A clear night: nothing between the observer and the sky but the air itself.</summary>
    public static SkyAir ClearNight { get; } = new(0.0, 0.0, 1.0);
}

/// <summary>
/// How much of the sky, and of the light a parent giant reflects, the weather lets through.
/// </summary>
/// <remarks>
/// The star pass switches the scene fog off, so nothing of the game's own weather reached the stars:
/// a dust storm -- nearly all fog and hardly any cloud -- left a clear starry sky over a dark night.
/// Clouds are drawn after the sky and cover it themselves; fog is not, so fog is what the sky has to
/// answer to. Planetshine is light on the ground and answers to both, the way moonlight does.
/// </remarks>
public static class SkyWeather
{
    /// <summary>How much of what is behind it a fully clouded sky hides.</summary>
    public const double CloudVeil = 0.85;

    /// <summary>Fog ratios: below the first nothing is hidden, from the second on <see cref="FogVeilMax"/> is.</summary>
    public const double FogRatioClear = 1.5;
    public const double FogRatioThick = 10.0;
    public const double FogVeilMax = 0.8;

    /// <summary>
    /// How much the sky's fog grows per unit of fog density, in the game's own sky shaders
    /// (<c>getFogAmountForSky</c> in <c>skycolor.fsh</c>: <c>fogMin + fogDensity * 120 - 0.12</c>).
    /// </summary>
    public const double SkyFogPerDensity = 120.0;

    /// <summary>How much of what is behind them cloud and fog hide together.</summary>
    public static double WeatherVeil(double cloudDensity, double fogRatio, double weatherFog = 0.0)
    {
        var cloud = Math.Clamp(cloudDensity, 0.0, 1.0) * CloudVeil;
        var fog = FogVeil(fogRatio, weatherFog);
        return 1.0 - ((1.0 - cloud) * (1.0 - fog));
    }

    /// <summary>How much of the sky fog alone hides: the larger of the two ways of reading it.</summary>
    public static double FogVeil(double fogRatio, double weatherFog)
    {
        var fogReach = Math.Clamp((fogRatio - FogRatioClear) / (FogRatioThick - FogRatioClear), 0.0, 1.0);
        return Math.Max(fogReach * FogVeilMax, Math.Clamp(weatherFog, 0.0, 1.0));
    }

    /// <summary>
    /// How much of the sky the weather's fog hides, from what it adds over the client's clear-weather
    /// fog: the game's own rule for its sun and moon, taken on the excess only so a clear sky at any
    /// view distance hides nothing. A dust storm (a fog density of 35, which the game divides by
    /// 1000) hides everything; a light mist part of it.
    /// </summary>
    public static double WeatherFogVeil(double fogDensityExcess, double fogMinExcess)
        => Math.Clamp(Math.Max(0.0, fogMinExcess) + (Math.Max(0.0, fogDensityExcess) * SkyFogPerDensity), 0.0, 1.0);

    /// <summary>What fog lets through of the sky behind it; clouds already cover what they cover when drawn.</summary>
    public static float FogOpacity(SkyAir air)
        => (float)Math.Clamp(1.0 - FogVeil(air.FogRatio, air.WeatherFog), 0.0, 1.0);

    /// <summary>
    /// How much of a giant's reflected light reaches the ground through the weather: what cloud and
    /// fog let through, so an overcast night is dark even under a full giant.
    /// </summary>
    public static double PlanetshineWeatherShare(double cloudDensity, double fogRatio, double weatherFog = 0.0)
        => Math.Clamp(1.0 - WeatherVeil(cloudDensity, fogRatio, weatherFog), 0.0, 1.0);
}
