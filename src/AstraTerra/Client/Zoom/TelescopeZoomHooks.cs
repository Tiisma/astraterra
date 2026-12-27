using AstraTerra.Observation;
using Vintagestory.API.Client;

namespace AstraTerra.Client.Zoom;

public static class TelescopeZoomHooks
{
    private static EnumCameraMode? previousMode;
    public static ICoreClientAPI? Api { get; private set; }

    public static void Initialize(ICoreClientAPI api)
    {
        Api = api;
    }

    public static void Reset()
    {
        previousMode = null;
        Api = null;
    }

    public static float AdjustFov(float fov)
    {
        return TelescopeScopeState.IsScoped ? fov * TelescopeScopeState.GetFovMultiplier() : fov;
    }

    public static EnumCameraMode AdjustCameraMode(EnumCameraMode mode)
    {
        if (TelescopeScopeState.IsScoped)
        {
            previousMode ??= mode;
            return EnumCameraMode.FirstPerson;
        }

        var restored = previousMode ?? mode;
        previousMode = null;
        return restored;
    }
}
