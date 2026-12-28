using System.Text;
using AstraTerra.Items;
using AstraTerra.Observation;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace AstraTerra.Blocks;

/// <summary>A tripod, the one handheld telescope standing on it, and where that telescope points.</summary>
/// <remarks>
/// <see cref="BlockEntityDisplay"/> draws the stored telescope's own model, so the tripod always
/// shows the instrument that was put on it, and drops it again when the block is broken.
/// </remarks>
public sealed class BlockEntityTelescopeTripod : BlockEntityDisplay, ITelescopeMount
{
    private readonly InventoryGeneric inventory;

    public BlockEntityTelescopeTripod()
    {
        inventory = new InventoryDisplayed(this, 1, "telescopetripod-0", null);
    }

    public override InventoryBase Inventory => inventory;

    public override string InventoryClassName => "telescopetripod";

    public override string AttributeTransformCode => "onTripodTransform";

    public override int DisplayedItems => 1;

    public ItemStack? Telescope => inventory[0]?.Itemstack;

    public BlockPos MountPos => Pos;

    public MountedSight? Sight { get; private set; }

    public TelescopeOptics? Optics => (Telescope?.Collectible as ItemTelescope)?.Optics;

    /// <summary>Points a newly placed tripod the way the player who placed it is facing.</summary>
    public void FaceTowards(float yaw)
    {
        Sight = MountedSight.Initial(yaw);
        MarkDirty(true);
    }

    /// <summary>Stands one telescope on the tripod. Fails if there is already one, or this is not one.</summary>
    public bool TryMount(ItemSlot? from)
    {
        if (Telescope is not null
            || from?.Itemstack?.Collectible is not ItemTelescope
            || from.TryPutInto(Api.World, inventory[0], 1) == 0)
        {
            return false;
        }

        from.MarkDirty();
        MarkDirty(true);
        return true;
    }

    /// <summary>Lifts the telescope off, into the player's hands or onto the ground if they are full.</summary>
    public bool TryTake(IPlayer byPlayer)
    {
        if (Telescope is not { } stack) return false;

        inventory[0].Itemstack = null;
        inventory[0].MarkDirty();
        if (byPlayer.InventoryManager?.TryGiveItemstack(stack) != true)
        {
            Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(0.5, 1, 0.5));
        }

        MarkDirty(true);
        return true;
    }

    protected override float[][] genTransformationMatrices()
        => [TripodMount.Matrix(Sight ?? MountedSight.Initial(0))];

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        if (Telescope is { } stack) dsc.AppendLine(stack.GetName());
    }

    public override void OnReceivedClientPacket(
        IServerPlayer fromPlayer, int packetId, SerializedData data, ref CachedAccessPerms perms)
    {
        if (packetId != MountedSightSync.PacketId)
        {
            base.OnReceivedClientPacket(fromPlayer, packetId, data, ref perms);
            return;
        }

        if (MountedSightSync.Receive(data, ref perms, "telescope tripod") is { } sight)
        {
            Sight = sight;
            MarkDirty(true);
        }
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        MountedSightSync.Write(tree, Sight);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        Sight = MountedSightSync.Read(tree);

        // Both the telescope and its aim are part of what is drawn.
        RedrawAfterReceivingTreeAttributes(worldForResolving);
    }
}
