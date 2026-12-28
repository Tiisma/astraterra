using AstraTerra.Observation;
using Vintagestory.API.Common;

namespace AstraTerra.Items;

/// <summary>
/// A plate out of its instrument. Clicked onto an astrolabe in an inventory it changes places with the
/// one seated there; see <see cref="ItemAstrolabe.TryMergeStacks"/>. Held up, it shows its engraving, or
/// lets a blank be worked out for any latitude and cut with a chisel.
/// </summary>
/// <remarks>
/// Only blanks are cut here, so a chisel can never spoil a finished plate. Sighting the pole with the
/// plate in an astrolabe still recuts anything.
/// </remarks>
public sealed class ItemAstrolabePlate : ItemPlateHolder
{
    public override void OnHeldInteractStart(
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        bool firstEvent,
        ref EnumHandHandling handling)
    {
        handling = EnumHandHandling.PreventDefault;
        AstrolabePlateCutting.Restart(byEntity?.Attributes);

        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            AstrolabePlateDraft.Open(AstrolabeCalibrationStore.ReadLatitude(slot?.Itemstack));
        }
    }

    /// <remarks>
    /// Never ends itself, on either side. The client would otherwise let go on its own count, and the
    /// server, a moment behind, would see the button released just short of the end.
    /// </remarks>
    public override bool OnHeldInteractStep(
        float secondsUsed,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel)
    {
        if (slot?.Itemstack is null || byEntity?.Attributes is not { } attributes)
        {
            return false;
        }

        var hasChisel = AstrolabePlateCutting.HasChisel((byEntity as EntityPlayer)?.Player);
        var cutting = hasChisel
            && byEntity.Controls.Sneak
            && !AstrolabeCalibrationStore.IsCalibrated(slot.Itemstack);
        var elapsed = AstrolabePlateCutting.Step(attributes, secondsUsed, cutting, out var started);

        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            AstrolabePlateDraft.Update(hasChisel, cutting, elapsed);
            if (started)
            {
                AstrolabePlateNetwork.Send(byEntity.Api, AstrolabePlateDraft.LatitudeDeg);
            }
        }
        else if (byEntity.World.Side == EnumAppSide.Server)
        {
            AstrolabePlateCutting.TryFinish(slot, attributes, elapsed, byEntity.World.Calendar.TotalDays);
        }

        return true;
    }

    public override void OnHeldInteractStop(
        float secondsUsed,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel)
        => Finish(byEntity);

    public override bool OnHeldInteractCancel(
        float secondsUsed,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        EnumItemUseCancelReason cancelReason)
    {
        Finish(byEntity);
        return true;
    }

    private static void Finish(EntityAgent? byEntity)
    {
        AstrolabePlateCutting.Clear(byEntity?.Attributes);
        if (LocalObservationGate.IsLocalPlayerInteraction(byEntity))
        {
            AstrolabePlateDraft.Close();
        }
    }
}
