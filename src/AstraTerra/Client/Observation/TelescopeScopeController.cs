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

        sight = (sight with { Zoom = TelescopeScopeState.ZoomStep }).Aim(player.CameraYaw, player.CameraPitch, dragging, TelescopeScopeState.Optics);
        Point(player, sight.Yaw, sight.Pitch);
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
