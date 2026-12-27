using System.Numerics;

namespace AstraTerra.Observation;

/// <summary>Shared screen geometry for the telescope overlay and the sky behind it.</summary>
public readonly record struct TelescopeAperture(int Width, int Height)
{
    public float Size => Math.Min(Width, Height) * .86f;
    public float Radius => Size * .5f * .90f;
    public float Feather => Math.Max(2f, Radius * .01f);

    // Convert normalized device coordinates to units of the padded lens radius.
    // Zero leaves the entire frame visible. God rays can sample all the way to
    // the edge of the screen, even when the corresponding sky is masked.
    public Vector2 SkyScale(TelescopeAperture uploadedMask, bool godRays)
    {
        if (Width <= 0 || Height <= 0 || this != uploadedMask || godRays) return default;
        // Retain a margin around the entire feather for bloom, AA and filtering.
        var paddedRadius = Radius + Feather + Math.Max(16f, Height * .07f);
        return new Vector2(Width, Height) * (.5f / paddedRadius);
    }
}
