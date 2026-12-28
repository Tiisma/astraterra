using AstraTerra.Client.Observation;

namespace AstraTerra.Observation;

/// <summary>The instruments a player can look through, plainest first.</summary>
public enum TelescopeTier
{
    Brass,
    Precision,
    DeepSky
}

/// <summary>What one telescope's glass can do: how many zoom steps it has and how far they reach.</summary>
public readonly record struct TelescopeOptics(TelescopeTier Tier, int Steps, float NarrowestField)
{
    public static readonly TelescopeOptics Brass = new(
        TelescopeTier.Brass,
        TelescopeObservationState.MaxZoomStep,
        TelescopeObservationState.MaxZoomFovMultiplier);

    public static readonly TelescopeOptics Precision = new(
        TelescopeTier.Precision,
        TelescopeObservationState.PrecisionMaxZoomStep,
        TelescopeObservationState.PrecisionMaxZoomFovMultiplier);

    public static readonly TelescopeOptics DeepSky = new(
        TelescopeTier.DeepSky,
        MountedSight.Steps,
        MountedSight.NarrowestField);

    /// <summary>The share of the naked-eye field left at this zoom step.</summary>
    public float FieldAt(int step) => Tier == TelescopeTier.DeepSky
        ? MountedSight.FieldAt(Math.Clamp(step, 1, Steps))
        : TelescopeObservationState.GetFovMultiplier(step, Steps, NarrowestField);

    /// <summary>The same thing as an observer would say it.</summary>
    public int MagnificationAt(int step) => (int)MathF.Round(1f / FieldAt(step));
}
