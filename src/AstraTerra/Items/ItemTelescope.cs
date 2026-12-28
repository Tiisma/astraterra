using System.Text;
using AstraTerra.Client.Observation;
using AstraTerra.Observation;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace AstraTerra.Items;

public abstract class ItemTelescope : Item
{
    protected virtual int MaxZoomStep => TelescopeObservationState.MaxZoomStep;
    protected virtual float MaxZoomFovMultiplier => TelescopeObservationState.MaxZoomFovMultiplier;

    public override void OnHeldInteractStart(
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        bool firstEvent,
        ref EnumHandHandling handling)
    {
        handling = EnumHandHandling.PreventDefault;
        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            TelescopeScopeState.Begin(MaxZoomStep, MaxZoomFovMultiplier);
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
            TelescopeScopeState.Begin(MaxZoomStep, MaxZoomFovMultiplier);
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
