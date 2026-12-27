using System.Numerics;

namespace AstraTerra.Astronomy;

/// <summary>Weather parameters in the rotating map frame. Width and height are full spans.</summary>
public sealed record NearBodyWeather(float Red, float Green, float Blue, float Rim, int Bands,
    double WindTurnsPerDay, double StormLongitudeTurns, double StormLatitudeDeg, double StormWidthDeg,
    double StormHeightDeg, float StormRed, float StormGreen, float StormBlue)
{
    // Keep the absolute calendar in double precision. Only send fractional
    // cycles to the GPU, so long saves, rewind and time jumps share a phase.
    public (Vector4 Jets, Vector4 Vortex) At(double days)
    {
        var drift = days * WindTurnsPerDay;
        var wind = Wrap(drift);
        var (sin, cos) = Math.SinCos(Math.Tau * Wrap(StormLongitudeTurns + 6 * drift));
        // Between jets the vortex drifts more slowly than the fastest belt.
        var centre = Wrap(StormLongitudeTurns + .35 * drift);
        var width = Math.Clamp(StormWidthDeg, 1, 90) / 720;
        var height = Math.Clamp(StormHeightDeg, 1, 50) / 360;
        return (new(Math.Clamp(Bands, 1, 32), wind, (float)cos, (float)sin),
            new(centre, (float)(.5 - Math.Clamp(StormLatitudeDeg, -60, 60) / 180),
                (float)width, (float)height));
    }

    private static float Wrap(double turns) => (float)(turns - Math.Floor(turns));
}

/// <summary>Reflected sunlight received by a sibling moon, in the common orbital frame.</summary>
public static class MoonPlanetshine
{
    public static Vector4 At(in NearBodyShadows parent, in NearBodyShadows moon, Vector3 sun)
    {
        if (parent.Radius <= 0 || moon.Body.Kind != NearBodyKind.Moon) return Vector4.Zero;
        var toParent = parent.Center - moon.Center;
        var distanceSquared = toParent.LengthSquared();
        if (distanceSquared <= parent.Radius * parent.Radius) return Vector4.Zero;
        var direction = toParent / MathF.Sqrt(distanceSquared);
        // Phase as seen from this moon (not the player). A Lambertian sphere
        // reflects no direct light back into its own umbra.
        var cosine = Math.Clamp(-Vector3.Dot(direction, sun), -1, 1);
        if (cosine <= -1) return Vector4.Zero;
        var phase = (MathF.Sqrt(1 - cosine*cosine) + MathF.Acos(-cosine)*cosine) / MathF.PI;
        var flux = (2f / 3f) * Math.Clamp((float)parent.Body.Brightness, 0, 1) * MathF.Max(phase, 0)
            * parent.Radius * parent.Radius / distanceSquared;
        // Convert irradiance to the same perceptual scale as direct diffuse
        // shading and keep reflected light below a sunlit moon's brightness.
        return new Vector4(direction, .48f * MathF.Sqrt(flux) * (float)moon.Body.Brightness);
    }
}
