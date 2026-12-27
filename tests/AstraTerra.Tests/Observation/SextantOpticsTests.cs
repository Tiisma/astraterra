using AstraTerra.Observation;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class SextantOpticsTests
{
    [Fact]
    public void An_Item_That_Says_Nothing_Is_The_Brass_Sextant()
    {
        Assert.Same(SextantOptics.Brass, SextantOptics.OfInstrument(null));
        Assert.Same(SextantOptics.Brass, SextantOptics.OfInstrument(Item("{}")));
        Assert.Equal(SextantOptics.Brass.Shades, SextantOptics.OfInstrument(Item("{\"sextant\":{\"field\":0.5}}")).Shades);
    }

    [Theory]
    [InlineData("sextant-wooden.json", 60.0, 0)]
    [InlineData("sextant-simple.json", 15.0, 0)]
    [InlineData("sextant.json", 5.0, 3)]
    [InlineData("sextant-solar.json", 5.0, 4)]
    public void Each_Sextant_Has_Its_Own_Drum_And_Glass(string file, double drumArcmin, int shades)
    {
        var optics = Shipped(file);

        Assert.Equal(drumArcmin, optics.DrumStepDeg * 60.0, 6);
        Assert.Equal(shades, optics.Shades.Count);
        Assert.Equal(file == "sextant-solar.json", optics.Shades.Contains(SextantShade.Sun));

        // One notch must never be able to step clean over the line.
        Assert.True(optics.DrumStepDeg <= 2.0 * optics.ContactDeg);
    }

    [Fact]
    public void Each_Step_Up_Reads_Finer_And_Magnifies_More()
    {
        string[] ladder = ["sextant-wooden.json", "sextant-simple.json", "sextant.json"];
        foreach (var (lower, higher) in ladder.Zip(ladder.Skip(1)))
        {
            Assert.True(Resolution(lower) > Resolution(higher));
            Assert.True(Shipped(lower).Field > Shipped(higher).Field);
        }
    }

    [Fact]
    public void The_Solar_Sextant_Is_The_Brass_One_With_A_Filter_And_Nothing_Else()
    {
        var brass = Shipped("sextant.json");
        var solar = Shipped("sextant-solar.json");

        Assert.Equal(Resolution("sextant.json"), Resolution("sextant-solar.json"));
        Assert.Equal(brass, solar with { Shades = brass.Shades });
        Assert.Equal([.. brass.Shades, SextantShade.Sun], solar.Shades);
    }

    [Theory]
    [InlineData(SextantShade.Clear)]
    [InlineData(SextantShade.Red)]
    [InlineData(SextantShade.Green)]
    [InlineData(SextantShade.Smoke)]
    public void Only_The_Sun_Filter_Reads_The_Sun_And_It_Reads_Nothing_Else(SextantShade shade)
    {
        Assert.False(SextantShades.CanRead(shade, isSun: true));
        Assert.True(SextantShades.CanRead(shade, isSun: false));
        Assert.True(SextantShades.CanRead(SextantShade.Sun, isSun: true));
        Assert.False(SextantShades.CanRead(SextantShade.Sun, isSun: false));
    }

    [Fact]
    public void Shades_Swing_In_Order_And_Back_Out()
    {
        var optics = Shipped("sextant-solar.json");
        var shade = SextantShade.Clear;
        foreach (var expected in optics.Shades)
        {
            shade = optics.NextShade(shade);
            Assert.Equal(expected, shade);
            var (red, green, blue) = SextantShades.Transmission(shade);
            Assert.True(red + green + blue < 3f);
        }

        Assert.Equal(SextantShade.Clear, optics.NextShade(shade));
        Assert.Equal(SextantShade.Clear, Shipped("sextant-simple.json").NextShade(SextantShade.Clear));
    }

    [Fact]
    public void A_Shade_Is_Put_Away_On_Picking_Up_A_Sextant_Without_It()
    {
        SextantReadingState.Reset();
        SextantReadingState.Begin(SextantOptics.Brass);
        Assert.Equal(SextantShade.Red, SextantReadingState.CycleShade());
        SextantReadingState.End();

        SextantReadingState.Begin(SextantOptics.Brass);
        Assert.Equal(SextantShade.Red, SextantReadingState.Shade);
        SextantReadingState.End();

        SextantReadingState.Begin(Shipped("sextant-simple.json"));
        Assert.Equal(SextantShade.Clear, SextantReadingState.Shade);
        SextantReadingState.Reset();
    }

    [Fact]
    public void Misspelled_Shades_Are_Left_Out()
        => Assert.Equal(
            [SextantShade.Green],
            SextantOptics.OfInstrument(Item("{\"sextant\":{\"shades\":[\"purple\",\"green\",\"clear\",\"green\"]}}")).Shades);

    private static SextantOptics Shipped(string file) => SextantOptics.OfInstrument(ShippedItem(file));

    private static double Resolution(string file)
        => InstrumentResolution.OfInstrument(new ItemStack(ShippedItem(file)));

    private static Item ShippedItem(string file) => new()
    {
        Code = new AssetLocation("astraterra", Path.GetFileNameWithoutExtension(file)),
        Attributes = JsonObject.FromJson(File.ReadAllText(Path.Combine("assets/astraterra/itemtypes", file)))["attributes"]
    };

    private static Item Item(string attributes) => new() { Attributes = JsonObject.FromJson(attributes) };
}
