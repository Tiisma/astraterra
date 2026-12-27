using AstraTerra.Client.Observation;

namespace AstraTerra.Observation;

public static class TelescopeScopeState
{
    public static bool IsScoped { get; private set; }
    public static int ZoomStep { get; private set; } = 3;
    public static int MaxZoomStep { get; private set; } = TelescopeObservationState.MaxZoomStep;
    public static float MaxZoomFovMultiplier { get; private set; } = TelescopeObservationState.MaxZoomFovMultiplier;
    public static ObservationMode Mode { get; private set; } = ObservationMode.Observe;

    private static (int Zoom, int Steps, float Field, ObservationMode Mode)? handheld;
    public static bool IsMounted => handheld.HasValue;

    public static void BeginMounted(int zoom)
    {
        handheld ??= (ZoomStep, MaxZoomStep, MaxZoomFovMultiplier, Mode);
        MaxZoomStep = MountedSight.Steps;
        MaxZoomFovMultiplier = MountedSight.NarrowestField;
        ZoomStep = TelescopeObservationState.ClampZoomStep(zoom, MaxZoomStep);
        Mode = ObservationMode.Observe;
        IsScoped = true;
    }

    public static void Begin(
        int maxZoomStep = TelescopeObservationState.MaxZoomStep,
        float maxZoomFovMultiplier = TelescopeObservationState.MaxZoomFovMultiplier)
    {
        if (IsMounted) return;
        MaxZoomStep = Math.Max(TelescopeObservationState.MinZoomStep, maxZoomStep);
        MaxZoomFovMultiplier = Math.Clamp(maxZoomFovMultiplier, 0.01f, 0.45f);
        ZoomStep = TelescopeObservationState.ClampZoomStep(ZoomStep, MaxZoomStep);
        IsScoped = true;
    }

    public static void End()
    {
        if (handheld is { } saved)
        {
            (ZoomStep, MaxZoomStep, MaxZoomFovMultiplier, Mode) = saved;
            handheld = null;
        }
        IsScoped = false;
    }

    public static void CycleMode()
    {
        if (!IsMounted) Mode = TelescopeObservationState.NextMode(Mode);
    }

    public static void ScrollZoom(int deltaSteps)
    {
        ZoomStep = TelescopeObservationState.ClampZoomStep(ZoomStep + deltaSteps, MaxZoomStep);
    }

    public static float GetFovMultiplier()
    {
        if (IsMounted) return MountedSight.FieldAt(ZoomStep);
        return TelescopeObservationState.GetFovMultiplier(ZoomStep, MaxZoomStep, MaxZoomFovMultiplier);
    }
}
