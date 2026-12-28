using System.Text;
using AstraTerra.Client.Rendering;
using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace AstraTerra.Items;

/// <summary>
/// Anything that shows an engraved plate: the astrolabe with one seated in it, and a plate on its own.
/// </summary>
/// <remarks>
/// The engraving is on the itemstack and the game hands an item one model, so each is drawn from its
/// own stack. A blank plate needs nothing from here: it is what the item's own model shows.
/// </remarks>
public abstract class ItemPlateHolder : Item, IContainedMeshSource
{
    /// <summary>The model on a shelf or in a display case. Nothing back means the item's own.</summary>
    public MeshData GenMesh(ItemSlot slot, ITextureAtlasAPI targetAtlas, BlockPos atBlockPos)
        => AstrolabeMeshes.Active?.BuildDisplayMesh(
            this,
            AstrolabeCalibrationStore.ReadLatitude(slot?.Itemstack),
            targetAtlas)!;

    public string GetMeshCacheKey(ItemSlot slot)
        => AstrolabeMeshes.CacheKey(this, AstrolabeCalibrationStore.ReadLatitude(slot?.Itemstack));

    public override void OnBeforeRender(
        ICoreClientAPI capi,
        ItemStack itemstack,
        EnumItemRenderTarget target,
        ref ItemRenderInfo renderinfo)
    {
        base.OnBeforeRender(capi, itemstack, target, ref renderinfo);

        if (AstrolabeMeshes.Active?.Get(this, AstrolabeCalibrationStore.ReadLatitude(itemstack)) is { } engraved)
        {
            renderinfo.ModelRef = engraved;
        }
    }

    /// <summary>Says what is engraved, which is the only way to tell apart two plates cut close together.</summary>
    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
    {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);

        var stack = inSlot?.Itemstack;
        if (AstrolabeCalibrationStore.ReadLatitude(stack) is not { } latitude)
        {
            dsc.AppendLine(Lang.Get("astraterra:astrolabeplate-blank"));
            return;
        }

        if (AstrolabeCalibrationStore.IsWorkedOut(stack))
        {
            dsc.AppendLine(Lang.Get(
                "astraterra:astrolabeplate-workedout",
                AstrolabeCalibrationPolicy.FormatLatitude(latitude, workedOut: true)));
            return;
        }

        var where = AstrolabeCalibrationPolicy.FormatLatitude(latitude);
        dsc.AppendLine(AstrolabeCalibrationStore.ReadDay(stack) is { } day
            ? Lang.Get("astraterra:astrolabeplate-sighted", where, (int)Math.Floor(day) + 1)
            : Lang.Get("astraterra:astrolabeplate-cut", where));
    }
}
