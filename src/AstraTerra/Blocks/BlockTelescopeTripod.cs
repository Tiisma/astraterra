using AstraTerra.Items;
using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace AstraTerra.Blocks;

/// <summary>Legs for a handheld telescope: put one on, look through it, take it off again.</summary>
public sealed class BlockTelescopeTripod : Block
{
    /// <summary>The empty tripod being pointed at, if there is one.</summary>
    public static BlockEntityTelescopeTripod? EmptyTripodAt(IWorldAccessor? world, BlockSelection? selection)
        => selection is not null
            && world?.BlockAccessor.GetBlockEntity(selection.Position) is BlockEntityTelescopeTripod { Part: null } tripod
                ? tripod
                : null;

    public override bool DoPlaceBlock(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ItemStack byItemStack)
    {
        if (!base.DoPlaceBlock(world, byPlayer, blockSel, byItemStack)) return false;
        if (byPlayer?.Entity is { } entity
            && world.BlockAccessor.GetBlockEntity(blockSel.Position) is BlockEntityTelescopeTripod tripod)
        {
            tripod.FaceTowards(entity.Pos.Yaw);
        }

        return true;
    }

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BlockEntityTelescopeTripod tripod
            || byPlayer.InventoryManager?.ActiveHotbarSlot is not { } slot)
        {
            return false;
        }

        // A held telescope normally claims this click itself, before the block hears of it.
        if (tripod.Part is null)
        {
            if (slot.Itemstack?.Collectible is not ItemTelescope) return false;
            tripod.Add(byPlayer, slot);
            return true;
        }

        if (!slot.Empty) return false;

        if (byPlayer.Entity.Controls.Sneak)
        {
            tripod.Take(byPlayer);
        }
        else if (LocalObservationGate.IsLocalPlayerInteraction(byPlayer.Entity))
        {
            api.ModLoader.GetModSystem<AstraTerraModSystem>()?.ObserveThrough(tripod);
        }

        return true;
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(
        IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
    {
        var help = base.GetPlacedBlockInteractionHelp(world, selection, forPlayer);
        if (EmptyTripodAt(world, selection) is not null)
        {
            return [Help("astraterra:blockhelp-telescopetripod-mount"), .. help];
        }

        return
        [
            Help("astraterra:blockhelp-deepskytelescope"),
            Help("astraterra:blockhelp-telescopetripod-take", "sneak"),
            .. help
        ];
    }

    private static WorldInteraction Help(string code, string? hotkey = null)
        => new() { ActionLangCode = code, HotKeyCode = hotkey, MouseButton = EnumMouseButton.Right };
}
