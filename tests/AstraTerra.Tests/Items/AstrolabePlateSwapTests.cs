using AstraTerra.Items;
using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Xunit;

namespace AstraTerra.Tests.Items;

/// <summary>
/// Runs the game's own slot code, because what a click does is decided there: the astrolabe only
/// answers the questions it is asked along the way.
/// </summary>
public sealed class AstrolabePlateSwapTests
{
    [Fact]
    public void Clicking_A_Plate_Onto_The_Astrolabe_Trades_Engravings_And_Moves_Neither_Item()
    {
        var (slot, cursor) = (Astrolabe(45.3, 211), Plate(20, 5));

        Click(slot, cursor, EnumMouseButton.Left);

        Assert.IsType<ItemAstrolabe>(slot.Itemstack.Collectible);
        Assert.IsType<ItemAstrolabePlate>(cursor.Itemstack.Collectible);
        Assert.Equal((1, 1), (slot.StackSize, cursor.StackSize));
        Assert.Equal((20.0, 5.0), Engraving(slot));
        Assert.Equal((45.3, 211.0), Engraving(cursor));

        Click(slot, cursor, EnumMouseButton.Left);
        Assert.Equal((45.3, 211.0), Engraving(slot));
        Assert.Equal((20.0, 5.0), Engraving(cursor));
    }

    [Fact]
    public void A_Blank_Plate_Takes_The_Engraving_Out_And_Leaves_The_Astrolabe_Blank()
    {
        var (slot, cursor) = (Astrolabe(-35, 3), Plate());

        Click(slot, cursor, EnumMouseButton.Left);

        Assert.False(AstrolabeCalibrationStore.IsCalibrated(slot.Itemstack));
        Assert.Equal((-35.0, 3.0), Engraving(cursor));
    }

    [Fact]
    public void A_Right_Click_Swaps_The_Items_And_Loses_Neither_Engraving()
    {
        var (slot, cursor) = (Astrolabe(45, 1), Plate(20, 2));

        Click(slot, cursor, EnumMouseButton.Right);

        Assert.IsType<ItemAstrolabePlate>(slot.Itemstack.Collectible);
        Assert.IsType<ItemAstrolabe>(cursor.Itemstack.Collectible);
        Assert.Equal((20.0, 2.0), Engraving(slot));
        Assert.Equal((45.0, 1.0), Engraving(cursor));
    }

    [Theory]
    [InlineData(EnumMouseButton.Left)]
    [InlineData(EnumMouseButton.Wheel)]
    public void Automatic_Moves_Never_Change_The_Plate(EnumMouseButton button)
    {
        var (slot, cursor) = (Astrolabe(45, 1), Plate(20, 2));

        Assert.Equal(0, slot.Itemstack.Collectible.GetMergableQuantity(
            slot.Itemstack, cursor.Itemstack, EnumMergePriority.AutoMerge));
        var op = new ItemStackMoveOperation(null!, button, 0, EnumMergePriority.AutoMerge, 1) { WheelDir = 1 };
        cursor.TryPutInto(slot, ref op);

        Assert.Equal((45.0, 1.0), Engraving(slot));
        Assert.Equal((20.0, 2.0), Engraving(cursor));
    }

    [Fact]
    public void Clicking_Anything_Else_Onto_The_Astrolabe_Still_Swaps_The_Items()
    {
        var slot = Astrolabe(45, 1);
        var cursor = new OpenSlot(new ItemStack(new Item { ItemId = 3, Code = new AssetLocation("game:stick"), MaxStackSize = 1 }));

        Click(slot, cursor, EnumMouseButton.Left);

        Assert.IsType<ItemAstrolabe>(cursor.Itemstack.Collectible);
        Assert.Equal((45.0, 1.0), Engraving(cursor));
    }

    private static void Click(ItemSlot slot, ItemSlot cursor, EnumMouseButton button)
    {
        var op = new ItemStackMoveOperation(null!, button, 0, EnumMergePriority.DirectMerge);
        slot.ActivateSlot(cursor, ref op);
    }

    private static (double?, double?) Engraving(ItemSlot slot)
        => (AstrolabeCalibrationStore.ReadLatitude(slot.Itemstack), AstrolabeCalibrationStore.ReadDay(slot.Itemstack));

    private static OpenSlot Astrolabe(double latitude, double day)
        => Cut(new ItemAstrolabe { ItemId = 1, Code = new AssetLocation("astraterra:calibrated-astrolabe"), MaxStackSize = 1 }, latitude, day);

    private static OpenSlot Plate(double latitude, double day) => Cut(NewPlate(), latitude, day);

    private static OpenSlot Plate() => new(new ItemStack(NewPlate()));

    private static ItemAstrolabePlate NewPlate()
        => new() { ItemId = 2, Code = new AssetLocation("astraterra:astrolabe-plate"), MaxStackSize = 1 };

    private static OpenSlot Cut(Item item, double latitude, double day)
    {
        var stack = new ItemStack(item);
        AstrolabeCalibrationStore.Write(stack, latitude, day);
        return new OpenSlot(stack);
    }

    /// <summary>A slot with no inventory behind it, which the game otherwise asks what it may hold.</summary>
    private sealed class OpenSlot(ItemStack stack) : DummySlot(stack)
    {
        public override bool CanHold(ItemSlot sourceSlot) => true;
    }
}
