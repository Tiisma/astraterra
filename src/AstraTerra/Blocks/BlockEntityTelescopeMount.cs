using System.Text;
using AstraTerra.Observation;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace AstraTerra.Blocks;

/// <summary>A telescope mount with a saved sight and one place for a part the player can add or remove.</summary>
/// <remarks>
/// <see cref="BlockEntityDisplay"/> draws the part's own model, saves it, and drops it when the block
/// is broken. A mount saved before it had a slot simply loads with the slot empty.
/// </remarks>
public abstract class BlockEntityTelescopeMount : BlockEntityDisplay, ITelescopeMount
{
    private readonly InventoryGeneric inventory;

    protected BlockEntityTelescopeMount(string inventoryClassName)
    {
        InventoryClassName = inventoryClassName;
        inventory = new InventoryDisplayed(this, 1, inventoryClassName + "-0", null);
    }

    public override InventoryBase Inventory => inventory;

    public override string InventoryClassName { get; }

    public override string AttributeTransformCode => "onTelescopeMountTransform";

    public override int DisplayedItems => 1;

    public BlockPos MountPos => Pos;

    public MountedSight? Sight { get; protected set; }

    public abstract TelescopeOptics? Optics { get; }

    public abstract bool HasClockDrive { get; }

    /// <summary>The part standing in the slot, if any.</summary>
    public ItemStack? Part => inventory[0]?.Itemstack;

    protected abstract bool Accepts(CollectibleObject part);

    /// <summary>Whether what is in this slot could be added now.</summary>
    public bool CanAdd(ItemSlot? from) => Part is null && from?.Itemstack?.Collectible is { } part && Accepts(part);

    /// <summary>Adds the held part for a player. Only the server moves the item.</summary>
    public void Add(IPlayer? byPlayer, ItemSlot from)
    {
        if (!MayChange(byPlayer) || !CanAdd(from) || from.TryPutInto(Api.World, inventory[0], 1) == 0) return;

        from.MarkDirty();
        PartChanged();
    }

    /// <summary>Takes the part off, into the player's hands or onto the ground if they are full.</summary>
    public void Take(IPlayer? byPlayer)
    {
        if (!MayChange(byPlayer) || Part is not { } stack) return;

        inventory[0].Itemstack = null;
        inventory[0].MarkDirty();
        if (byPlayer!.InventoryManager?.TryGiveItemstack(stack) != true)
        {
            Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(0.5, 1, 0.5));
        }

        PartChanged();
    }

    private bool MayChange(IPlayer? byPlayer)
        => Api.Side == EnumAppSide.Server
            && byPlayer is not null
            && Api.World.Claims.TryAccess(byPlayer, Pos, EnumBlockAccessFlags.Use);

    private void PartChanged()
    {
        Sight = Permitted(Sight);
        MarkDirty(true);
        if (Block?.Sounds?.Place is { } sound) Api.World.PlaySoundAt(sound, Pos, 0.5);
    }

    /// <summary>A sight cannot be driven by a clock that is not there.</summary>
    private MountedSight? Permitted(MountedSight? sight)
        => sight is { } value ? value with { Driven = value.Driven && HasClockDrive } : null;

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        if (Part is { } stack) dsc.AppendLine(stack.GetName());
    }

    public override void OnReceivedClientPacket(
        IServerPlayer fromPlayer, int packetId, SerializedData data, ref CachedAccessPerms perms)
    {
        if (packetId != MountedSightSync.PacketId)
        {
            base.OnReceivedClientPacket(fromPlayer, packetId, data, ref perms);
            return;
        }

        if (MountedSightSync.Receive(data, ref perms, InventoryClassName) is { } sight)
        {
            Sight = Permitted(sight);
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

        // Both the part and the aim are part of what is drawn.
        RedrawAfterReceivingTreeAttributes(worldForResolving);
    }
}
