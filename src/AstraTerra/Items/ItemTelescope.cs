using System.Text;
using AstraTerra.Blocks;
using AstraTerra.Observation;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace AstraTerra.Items;

public abstract class ItemTelescope : Item
{
    public abstract TelescopeOptics Optics { get; }

    public override void OnHeldInteractStart(
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        bool firstEvent,
        ref EnumHandHandling handling)
    {
        handling = EnumHandHandling.PreventDefault;

        // An empty tripod under the crosshair takes the telescope instead of raising it to the eye.
        if (BlockTelescopeTripod.EmptyTripodAt(byEntity.World, blockSel) is { } tripod)
        {
            BlockTelescopeTripod.Mount(byEntity.World, (byEntity as EntityPlayer)?.Player, tripod, slot);
            return;
        }

        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            TelescopeScopeState.Begin(Optics);
        }
    }

    public override bool OnHeldInteractStep(
        float secondsUsed,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel)
    {
        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            // Still holding the click that mounted it, before the server has emptied the hand.
            if (!TelescopeScopeState.IsScoped && BlockTelescopeTripod.EmptyTripodAt(byEntity.World, blockSel) is not null)
            {
                return false;
            }

            TelescopeScopeState.Begin(Optics);
        }
        return true;
    }

    public override void OnHeldInteractStop(
        float secondsUsed,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel)
    {
        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            TelescopeScopeState.End();
        }
    }

    public override bool OnHeldInteractCancel(
        float secondsUsed,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        EnumItemUseCancelReason cancelReason)
    {
        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            TelescopeScopeState.End();
        }
        return true;
    }

    public override bool MatchesForCrafting(ItemStack inputStack, IRecipeBase recipe, IRecipeIngredient ingredient)
        => SunFilter.MatchesForCrafting(inputStack, recipe) && base.MatchesForCrafting(inputStack, recipe, ingredient);

    public override void OnConsumedByCrafting(
        ItemSlot[] allInputSlots,
        ItemSlot stackInSlot,
        IRecipeBase recipe,
        IRecipeIngredient fromIngredient,
        IPlayer byPlayer,
        int quantity)
    {
        SunFilter.OnConsumedByCrafting(stackInSlot, recipe);
        base.OnConsumedByCrafting(allInputSlots, stackInSlot, recipe, fromIngredient, byPlayer, quantity);
    }

    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
    {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
        if (SunFilter.IsFitted(inSlot?.Itemstack))
        {
            dsc.AppendLine(Lang.Get("astraterra:sunfilter-fitted"));
        }
    }
}
