namespace AstraTerra.Observation;

/// <summary>The tinted glasses that swing between the sextant's two mirrors.</summary>
public enum SextantShade
{
    Clear,
    Red,
    Green,
    Smoke,
    Sun
}

public static class SextantShades
{
    /// <summary>How much red, green and blue the glass lets through.</summary>
    public static (float Red, float Green, float Blue) Transmission(SextantShade shade) => shade switch
    {
        SextantShade.Red => (0.62f, 0.20f, 0.12f),
        SextantShade.Green => (0.22f, 0.42f, 0.16f),
        SextantShade.Smoke => (0.14f, 0.13f, 0.12f),
        SextantShade.Sun => (1f, 0.62f, 0.28f),
        _ => (1f, 1f, 1f)
    };

    /// <summary>
    /// Whether a body can be read through this glass. The sun is too bright for anything but its own
    /// filter, and that filter is too dark for anything but the sun.
    /// </summary>
    public static bool CanRead(SextantShade shade, bool isSun) => (shade == SextantShade.Sun) == isSun;

    /// <summary>How many times over the picture is laid on itself.</summary>
    /// <remarks>
    /// A tint dims the sun and its glare alike. Multiplying the picture by itself leaves only what is
    /// already white, so the sun filter cuts the glare away and shows the disc with an edge to it.
    /// </remarks>
    public static int Density(SextantShade shade) => shade == SextantShade.Sun ? 6 : 1;
}
