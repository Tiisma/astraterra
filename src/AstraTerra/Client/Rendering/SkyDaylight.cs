using AstraTerra.Astronomy.Patches;
using Vintagestory.API.Client;

namespace AstraTerra.Client.Rendering;

/// <summary>
/// How bright the sky is, for anything drawn against it.
/// </summary>
/// <remarks>
/// The calendar's day-light strength is the light on the ground, and a parent giant adds its
/// planetshine to it: half a day's worth at midnight under a full giant. The sky stays black all
/// the same, so stars, planets and sibling moons must be judged against the sky's own brightness,
/// which keeps the eclipse but leaves planetshine out. With no giant the two are the same number.
/// </remarks>
public static class SkyDaylight
{
    public static double Read(ICoreClientAPI api) => Choose(api.World.Calendar.DayLightStrength, NearBodyLightPatchHost.ObserverSkyLight);

    /// <summary>The sky's brightness when it is known, the calendar's otherwise; clamped to [0, 1].</summary>
    public static double Choose(double calendarDaylight, float skyLight)
        => Math.Clamp(float.IsFinite(skyLight) ? skyLight : calendarDaylight, 0.0, 1.0);
}
