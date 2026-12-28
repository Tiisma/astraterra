using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace AstraTerra.Blocks;

public sealed class BlockDeepSkyTelescope : Block
{
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BlockEntityDeepSkyTelescope mount
            || byPlayer.InventoryManager?.ActiveHotbarSlot is not { } slot)
        {
            return false;
        }

        if (mount.CanAdd(slot))
        {
            mount.Add(byPlayer, slot);
            return true;
        }

        if (!slot.Empty) return false;

        if (byPlayer.Entity.Controls.Sneak && mount.HasClockDrive)
        {
            mount.Take(byPlayer);
        }
        else if (LocalObservationGate.IsLocalPlayerInteraction(byPlayer.Entity))
        {
            api.ModLoader.GetModSystem<AstraTerraModSystem>()?.ObserveThrough(mount);
        }

        return true;
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(
        IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
    {
        var hasClock = world.BlockAccessor.GetBlockEntity(selection.Position) is BlockEntityDeepSkyTelescope { HasClockDrive: true };
        return
        [
            new WorldInteraction
            {
                ActionLangCode = "astraterra:blockhelp-deepskytelescope",
                MouseButton = EnumMouseButton.Right
            },
            hasClock
                ? new WorldInteraction
                {
                    ActionLangCode = "astraterra:blockhelp-deepskytelescope-takeclock",
                    HotKeyCode = "sneak",
                    MouseButton = EnumMouseButton.Right
                }
                : new WorldInteraction
                {
                    ActionLangCode = "astraterra:blockhelp-deepskytelescope-fitclock",
                    MouseButton = EnumMouseButton.Right
                },
            .. base.GetPlacedBlockInteractionHelp(world, selection, forPlayer)
        ];
    }
}
