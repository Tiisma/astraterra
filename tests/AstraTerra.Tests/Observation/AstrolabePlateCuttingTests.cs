using AstraTerra.Observation;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class AstrolabePlateCuttingTests
{
    private const float Done = AstrolabePlateCutting.CutSeconds;

    private readonly TreeAttribute entity = new();
    private readonly DummySlot slot = new(new ItemStack());

    [Fact]
    public void A_Blank_Is_Cut_For_The_Chosen_Latitude_Once_The_Time_Is_Up()
    {
        Assert.True(AstrolabePlateCutting.Request(entity, slot.Itemstack, -20));

        Assert.False(StepTo(2f));
        Assert.False(StepTo(2f + Done - 0.1f));
        Assert.True(StepTo(2f + Done));

        Assert.Equal(-20.0, AstrolabeCalibrationStore.ReadLatitude(slot.Itemstack));
        Assert.Equal(4.0, AstrolabeCalibrationStore.ReadDay(slot.Itemstack));
        Assert.True(AstrolabeCalibrationStore.IsWorkedOut(slot.Itemstack));
    }

    /// <summary>The message sets the clock going; it can never be what ends it.</summary>
    [Fact]
    public void Naming_A_Latitude_Starts_The_Time_Again()
    {
        AstrolabePlateCutting.Request(entity, slot.Itemstack, 10);
        StepTo(0f);
        AstrolabePlateCutting.Request(entity, slot.Itemstack, 20);

        Assert.False(StepTo(Done));
        Assert.False(StepTo((2 * Done) - 0.1f));
        Assert.True(StepTo(2 * Done));
        Assert.Equal(20.0, AstrolabeCalibrationStore.ReadLatitude(slot.Itemstack));
    }

    [Fact]
    public void Letting_Go_Of_Sneak_Loses_The_Work_So_Far()
    {
        AstrolabePlateCutting.Request(entity, slot.Itemstack, 10);
        StepTo(0f);
        AstrolabePlateCutting.Step(entity, Done - 1f, cutting: false, out _);

        Assert.False(StepTo(Done));
        Assert.True(StepTo(2 * Done));
    }

    [Fact]
    public void Nothing_Is_Cut_Without_A_Latitude()
    {
        StepTo(0f);

        Assert.False(StepTo(Done));
        Assert.False(AstrolabeCalibrationStore.IsCalibrated(slot.Itemstack));
    }

    [Theory]
    [InlineData(91)]
    [InlineData(-91)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void A_Latitude_Past_A_Pole_Is_Refused(int latitude)
        => Assert.False(AstrolabePlateCutting.Request(entity, slot.Itemstack, latitude));

    [Fact]
    public void A_Finished_Plate_Is_Never_Cut_Again()
    {
        Assert.True(AstrolabePlateCutting.Request(entity, slot.Itemstack, 10));
        AstrolabeCalibrationStore.Write(slot.Itemstack, 45.3, 1);

        StepTo(0f);
        Assert.False(StepTo(Done));
        Assert.False(AstrolabePlateCutting.Request(entity, slot.Itemstack, 10));
        Assert.Equal(45.3, AstrolabeCalibrationStore.ReadLatitude(slot.Itemstack));
    }

    [Fact]
    public void Sighting_A_Worked_Out_Plate_Makes_It_A_Sighted_One()
    {
        AstrolabeCalibrationStore.WriteWorkedOut(slot.Itemstack.Attributes, 45, 1);
        AstrolabeCalibrationStore.Write(slot.Itemstack, 45.3, 2);

        Assert.False(AstrolabeCalibrationStore.IsWorkedOut(slot.Itemstack));
    }

    [Fact]
    public void How_It_Was_Found_Travels_With_The_Engraving()
    {
        var (astrolabe, plate) = (new TreeAttribute(), new TreeAttribute());
        AstrolabeCalibrationStore.Write(astrolabe, 45.3, 1);
        AstrolabeCalibrationStore.WriteWorkedOut(plate, 20, 2);

        AstrolabeCalibrationStore.Exchange(astrolabe, plate);

        Assert.True(astrolabe.GetBool(AstrolabeCalibrationStore.WorkedOutAttribute));
        Assert.False(plate.HasAttribute(AstrolabeCalibrationStore.WorkedOutAttribute));
    }

    [Theory]
    [InlineData(45, "latitude 45° N")]
    [InlineData(-7, "latitude 7° S")]
    [InlineData(0, "latitude 0°")]
    public void A_Chosen_Latitude_Is_Written_To_The_Whole_Degree(int latitude, string expected)
        => Assert.Equal(expected, AstrolabeCalibrationPolicy.FormatLatitude(latitude, workedOut: true));

    private bool StepTo(float secondsUsed)
        => AstrolabePlateCutting.TryFinish(
            slot,
            entity,
            AstrolabePlateCutting.Step(entity, secondsUsed, cutting: true, out _),
            totalDays: 4);
}
