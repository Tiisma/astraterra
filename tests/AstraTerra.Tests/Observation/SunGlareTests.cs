using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class SunGlareTests
{
    [Theory]
    [InlineData(-10.0, 0.0)]
    [InlineData(3.0, 0.0)]
    [InlineData(15.0, 1.0)]
    [InlineData(60.0, 1.0)]
    public void AltitudeFactorIsZeroWhenLowAndFullWhenHigh(double altitudeDeg, double expected)
    {
        Assert.Equal(expected, SunGlareLight.AltitudeFactor(altitudeDeg), 6);
    }

    [Fact]
    public void AltitudeFactorRisesBetweenThreeAndFifteenDegrees()
    {
        var low = SunGlareLight.AltitudeFactor(6.0);
        var middle = SunGlareLight.AltitudeFactor(9.0);
        var high = SunGlareLight.AltitudeFactor(12.0);

        Assert.InRange(low, 0.0, middle);
        Assert.Equal(0.5, middle, 6);
        Assert.InRange(high, middle, 1.0);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(1.0, 0.0)]
    [InlineData(-0.5, 1.0)]
    [InlineData(0.25, 0.75)]
    public void OvercastHidesTheSunAndAClearSkyDoesNot(double cloudDensity, double expected)
    {
        Assert.Equal(expected, SunGlareLight.CloudFactor(cloudDensity), 6);
    }

    [Fact]
    public void ATotalEclipseRemovesTheGlare()
    {
        Assert.Equal(0.0, SunGlareLight.Strength(45.0, 0.0, 1.0), 6);
        Assert.Equal(1.0, SunGlareLight.Strength(45.0, 0.0, 0.0), 6);
    }

    [Theory]
    [InlineData(GlareInstrument.BrassTelescope, 2.0, 2.0, true)]
    [InlineData(GlareInstrument.BrassTelescope, 2.2, 2.0, true)]
    [InlineData(GlareInstrument.BrassTelescope, 2.5, 2.0, false)]
    [InlineData(GlareInstrument.Sextant, 1.9, 30.0, true)]
    [InlineData(GlareInstrument.Sextant, 2.5, 30.0, false)]
    [InlineData(GlareInstrument.None, 0.0, 30.0, false)]
    public void TheSunIsInViewInsideTheFieldOrOnTheSightLine(GlareInstrument instrument, double angle, double field, bool expected)
    {
        Assert.Equal(expected, SunGlareLight.InView(instrument, angle, field));
    }

    [Fact]
    public void NothingHappensBeforeTheOnsetDelay()
    {
        var state = new SunGlareState();
        state.Update(2.9, SunGlareProfiles.Sextant, 1.0);

        Assert.Equal(0.0, state.White, 6);
    }

    [Fact]
    public void TheGlareReachesTheInstrumentsMaximumAfterTheRamp()
    {
        var state = new SunGlareState();
        for (var i = 0; i < 100; i++)
        {
            state.Update(0.05, SunGlareProfiles.BrassTelescope, 1.0);
        }

        Assert.Equal(SunGlareProfiles.BrassTelescope.MaxOpacity, state.White, 6);
    }

    [Fact]
    public void AWeakerSunGivesAWeakerGlare()
    {
        var state = new SunGlareState();
        for (var i = 0; i < 100; i++)
        {
            state.Update(0.05, SunGlareProfiles.PrecisionTelescope, 0.5);
        }

        Assert.Equal(0.5, state.White, 6);
    }

    [Fact]
    public void TheGlareLingersThenLeavesASpotThatFades()
    {
        var profile = SunGlareProfiles.BrassTelescope;
        var state = new SunGlareState();
        for (var i = 0; i < 100; i++)
        {
            state.Update(0.05, profile, 1.0);
        }

        state.Update(0.5, profile, 0.0);
        Assert.InRange(state.White, 0.01, profile.MaxOpacity);
        Assert.True(state.Afterimage > 0.0);

        state.Update(profile.PersistSeconds, profile, 0.0);
        Assert.True(state.IsClear);
    }

    [Fact]
    public void ResetClearsEverything()
    {
        var state = new SunGlareState();
        for (var i = 0; i < 100; i++)
        {
            state.Update(0.05, SunGlareProfiles.BrassTelescope, 1.0);
        }

        state.Reset();

        Assert.True(state.IsClear);
    }

    [Theory]
    [InlineData(GlareInstrument.BrassTelescope)]
    [InlineData(GlareInstrument.PrecisionTelescope)]
    [InlineData(GlareInstrument.Sextant)]
    public void EveryInstrumentHasAProfileAndTheEyeHasNone(GlareInstrument instrument)
    {
        Assert.NotNull(SunGlareProfiles.For(instrument));
        Assert.Null(SunGlareProfiles.For(GlareInstrument.None));
    }

    [Fact]
    public void DirectionMatchesTheSkyModelConvention()
    {
        var north = SunGlareLight.Direction(0.0, 0.0);
        var east = SunGlareLight.Direction(90.0, 0.0);
        var zenith = SunGlareLight.Direction(0.0, 90.0);

        Assert.Equal(-1.0, north.Z, 6);
        Assert.Equal(1.0, east.X, 6);
        Assert.Equal(1.0, zenith.Y, 6);
        var sighted = AstraTerra.Astronomy.SkyBodyModel.FromWorldDirection("x", east.X, east.Y, east.Z)!;
        Assert.Equal(90.0, sighted.AzimuthDeg, 6);
    }

    [Fact]
    public void TheSextantSeesTheSunOnItsDirectLine()
    {
        var sun = SunGlareLight.Direction(120.0, 30.0);

        var angle = SunGlareLight.SextantAngleFromSightDeg(sun, 120.0, 30.0, new SextantSight(0.0));

        Assert.Equal(0.0, angle, 4);
    }

    [Fact]
    public void TheSextantSeesTheSunInItsMirrorWhenTheArmBringsItDown()
    {
        var sun = SunGlareLight.Direction(120.0, 40.0);

        var withArm = SunGlareLight.SextantAngleFromSightDeg(sun, 120.0, 0.0, new SextantSight(40.0));
        var withoutArm = SunGlareLight.SextantAngleFromSightDeg(sun, 120.0, 0.0, new SextantSight(0.0));

        Assert.Equal(0.0, withArm, 4);
        Assert.Equal(40.0, withoutArm, 4);
        Assert.True(SunGlareLight.InView(GlareInstrument.Sextant, withArm, 0.0));
        Assert.False(SunGlareLight.InView(GlareInstrument.Sextant, withoutArm, 0.0));
    }

    [Theory]
    [InlineData(SextantShade.Clear, false)]
    [InlineData(SextantShade.Red, false)]
    [InlineData(SextantShade.Green, false)]
    [InlineData(SextantShade.Smoke, false)]
    [InlineData(SextantShade.Sun, true)]
    public void OnlyTheSolarFilterProtectsTheSextantEye(SextantShade shade, bool expected)
    {
        Assert.Equal(expected, SunGlareLight.SextantShadeProtects(shade));
    }
}
