using AstraTerra.Client.Observation;

namespace AstraTerra.Observation;

public static class TelescopeScopeState
{
    public static bool IsScoped { get; private set; }
    public static int ZoomStep { get; private set; } = 3;
    public static TelescopeOptics Optics { get; private set; } = TelescopeOptics.Brass;
    public static int MaxZoomStep => Optics.Steps;
    public static ObservationMode Mode { get; private set; } = ObservationMode.Observe;

    private static (int Zoom, TelescopeOptics Optics, ObservationMode Mode)? handheld;
    public static bool IsMounted => handheld.HasValue;

    /// <summary>Whether the mount's clock is following the sky, or null if it has no clock.</summary>
    public static bool? ClockDrive { get; set; }

    /// <summary>Looks through a telescope standing on its own legs, whichever telescope that is.</summary>
    public static void BeginMounted(int zoom, TelescopeOptics optics)
    {
        handheld ??= (ZoomStep, Optics, Mode);
        Optics = optics;
        ZoomStep = TelescopeObservationState.ClampZoomStep(zoom, MaxZoomStep);
        Mode = ObservationMode.Observe;
        IsScoped = true;
    }

    public static void Begin() => Begin(TelescopeOptics.Brass);

    public static void Begin(TelescopeOptics optics)
    {
        if (IsMounted) return;
        Optics = optics;
        ZoomStep = TelescopeObservationState.ClampZoomStep(ZoomStep, MaxZoomStep);
        IsScoped = true;
    }

    public static void End()
    {
        if (handheld is { } saved)
        {
            (ZoomStep, Optics, Mode) = saved;
            handheld = null;
        }
        IsScoped = false;
        ClockDrive = null;
    }

    public static void CycleMode()
    {
        if (!IsMounted) Mode = TelescopeObservationState.NextMode(Mode);
    }

    public static void ScrollZoom(int deltaSteps)
    {
        ZoomStep = TelescopeObservationState.ClampZoomStep(ZoomStep + deltaSteps, MaxZoomStep);
    }

    public static float GetFovMultiplier() => Optics.FieldAt(ZoomStep);
}
