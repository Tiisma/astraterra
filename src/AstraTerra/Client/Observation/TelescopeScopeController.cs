using AstraTerra.Astronomy;
using AstraTerra.Blocks;
using AstraTerra.Items;
using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace AstraTerra.Client.Observation;

/// <summary>Owns the local scope session, including exits that bypass held-item callbacks.</summary>
public sealed class TelescopeScopeController : IRenderer
{
    private ICoreClientAPI? api;
    private ITelescopeMount? mount;
    private MountedSight sight;
    private MountedSight? originalSight;
    private ClockDrive drive;
    private double siderealDeg;
    private float returnYaw;
    private float returnPitch;
    private bool dragging;

    // After vanilla mouse deltas, before PlayerCamera reads yaw and pitch at 0.03.
    public double RenderOrder => 0.02;
    public int RenderRange => 0;

    public void Start(ICoreClientAPI clientApi)
    {
        api = clientApi;
        TelescopeScopeState.End();
        clientApi.Event.RegisterRenderer(this, EnumRenderStage.Before, "AstraTerraTripod");
        clientApi.Event.MouseDown += OnMouseDown;
        clientApi.Event.MouseUp += OnMouseUp;
        clientApi.Event.AfterActiveSlotChanged += OnActiveSlotChanged;
        clientApi.Event.LeaveWorld += OnLeaveWorld;
    }

    public void Stop()
    {
        if (api is not null)
        {
            api.Event.UnregisterRenderer(this, EnumRenderStage.Before);
            api.Event.MouseDown -= OnMouseDown;
            api.Event.MouseUp -= OnMouseUp;
            api.Event.AfterActiveSlotChanged -= OnActiveSlotChanged;
            api.Event.LeaveWorld -= OnLeaveWorld;
        }

        OnLeaveWorld();
        api = null;
    }

    public void Dispose() => OnLeaveWorld();

    public void ObserveThrough(ITelescopeMount telescope)
    {
        if (api?.World.Player is not { } player || mount != null
            || telescope.Optics is not { } optics || !CanObserve(player, telescope)) return;

        mount = telescope;
        returnYaw = player.CameraYaw;
        returnPitch = player.CameraPitch;
        originalSight = telescope.Sight;
        sight = originalSight ?? MountedSight.Initial(returnYaw);
        TelescopeScopeState.BeginMounted(sight.Zoom, optics);
        SetDrive(sight.Driven, ReadSky(player).SiderealDeg);
        Point(player, sight.Yaw, sight.Pitch);
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (mount == null || api == null) return;
        var player = api.World.Player;
        if (!TelescopeScopeState.IsMounted || !api.Input.MouseGrabbed || mount.Optics != TelescopeScopeState.Optics
            || !CanObserve(player, mount))
        {
            LeaveMount();
            return;
        }

        // Somebody else may fit the clock, or take it off, while this observer is looking.
        if (mount.HasClockDrive != TelescopeScopeState.ClockDrive.HasValue) SetDrive(sight.Driven, ReadSky(player).SiderealDeg);

        var standing = sight with { Zoom = TelescopeScopeState.ZoomStep };
        sight = standing.Aim(player.CameraYaw, player.CameraPitch, dragging, TelescopeScopeState.Optics);
        if (sight.Driven)
        {
            // The drag was made against the last frame's sky, so the drive is reset there and then
            // carried on to this one; otherwise every drag would lose a frame of the sky's turn.
            if (sight != standing) drive = ClockDrive.Engage(sight, siderealDeg);
            (var latitudeDeg, siderealDeg) = ReadSky(player);
            sight = drive.Follow(sight, latitudeDeg, siderealDeg);
        }

        Point(player, sight.Yaw, sight.Pitch);
    }

    private void SetDrive(bool on, double nowDeg)
    {
        var hasClock = mount?.HasClockDrive == true;
        siderealDeg = nowDeg;
        sight = sight with { Driven = on && hasClock };
        drive = ClockDrive.Engage(sight, nowDeg);
        TelescopeScopeState.ClockDrive = hasClock ? sight.Driven : null;
    }

    /// <summary>The observer's latitude and sidereal angle, read as the sky renderer reads them.</summary>
    private (double LatitudeDeg, double SiderealDeg) ReadSky(IClientPlayer player)
    {
        var world = api!.World;
        var calendar = world.Calendar;
        var pos = player.Entity.Pos;
        return (
            LatitudeMapper.MapGameLatitude(pos.Z, calendar.OnGetLatitude is null ? null : z => calendar.OnGetLatitude(z)),
            CelestialMath.GetVanillaAlignedLocalSiderealAngle(
                calendar.TotalDays,
                Math.Max(1, calendar.DaysPerYear),
                Math.Max(1.0, calendar.HoursPerDay),
                ObserverLongitude.ForObserver(pos.X, world)));
    }

    private static bool CanObserve(IClientPlayer player, ITelescopeMount telescope)
    {
        var entity = player.Entity;
        return entity.Alive && entity.MountedOn == null && !entity.Swimming
            && !entity.Controls.TriesToMove && !entity.Controls.Jump
            && player.InventoryManager?.ActiveHotbarSlot?.Empty == true
            && entity.Pos.Dimension == telescope.MountPos.dimension
            && entity.Pos.SquareDistanceTo(telescope.MountPos.X + .5, telescope.MountPos.Y + .5, telescope.MountPos.Z + .5) <= 9
            && entity.World.BlockAccessor.GetBlockEntity(telescope.MountPos) is ITelescopeMount standing
            && ReferenceEquals(standing, telescope);
    }

    private static void Point(IClientPlayer player, float yaw, float pitch)
    {
        player.CameraYaw = player.Entity.Pos.Yaw = yaw;
        player.CameraPitch = player.Entity.Pos.Pitch = pitch;
    }

    private void OnMouseDown(MouseEvent args)
    {
        if (mount == null || args.Handled) return;
        if (args.Button == EnumMouseButton.Right) LeaveMount();
        else if (args.Button == EnumMouseButton.Left) dragging = true;
        else if (args.Button != EnumMouseButton.Middle) return;
        else if (mount.HasClockDrive && api?.World.Player is { } player)
            SetDrive(!sight.Driven, ReadSky(player).SiderealDeg);
        args.Handled = true;
    }

    private void OnMouseUp(MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left) dragging = false;
        if (args.Button == EnumMouseButton.Right && mount == null) TelescopeScopeState.End();
    }

    private void OnActiveSlotChanged(ActiveSlotChangeEventArgs _)
    {
        // Changing slots can bypass the original handheld item's cancellation callback.
        if (mount != null) LeaveMount();
        else if (api?.World?.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack?.Collectible is not ItemTelescope)
            TelescopeScopeState.End();
    }

    private void LeaveMount()
    {
        if (mount != null && api?.World.Player is { } player)
        {
            Point(player, returnYaw, returnPitch);
            sight = sight with { Zoom = TelescopeScopeState.ZoomStep };
            if (sight != originalSight && ReferenceEquals(api.World.BlockAccessor.GetBlockEntity(mount.MountPos), mount))
                MountedSightSync.Send(api, mount, sight);
        }

        OnLeaveWorld();
    }

    private void OnLeaveWorld()
    {
        mount = null;
        dragging = false;
        TelescopeScopeState.End();
    }
}
