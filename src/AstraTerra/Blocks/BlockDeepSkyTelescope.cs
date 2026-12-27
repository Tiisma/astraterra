using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace AstraTerra.Blocks;

public sealed class BlockDeepSkyTelescope : Block
{
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (byPlayer.InventoryManager?.ActiveHotbarSlot?.Empty != true
            || world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BlockEntityDeepSkyTelescope mount)
        {
            return false;
        }

        if (LocalObservationGate.IsLocalPlayerInteraction(byPlayer.Entity))
        {
            api.ModLoader.GetModSystem<AstraTerraModSystem>()?.ObserveThrough(mount);
        }

        return true;
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(
        IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        => [new WorldInteraction
        {
            ActionLangCode = "astraterra:blockhelp-deepskytelescope",
            MouseButton = EnumMouseButton.Right
        }, .. base.GetPlacedBlockInteractionHelp(world, selection, forPlayer)];
}
