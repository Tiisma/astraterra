using AstraTerra.Astronomy;
using AstraTerra.Client.Rendering;
using Xunit;

namespace AstraTerra.Tests.Client.Rendering;

public sealed class AstrolabeDialTests
{
    [Theory]
    [InlineData(1920, 1080, 1.0)]
    [InlineData(1280, 720, 1.0)]
    [InlineData(2560, 1440, 1.5)]
    [InlineData(3440, 1440, 1.0)]
    public void The_Dial_And_Its_Words_Clear_The_Middle_And_The_Hotbar(int width, int height, double scale)
    {
        const float textWidth = 440;
        const float textHeight = 210;
        var layout = AstrolabeDialLayout.Fit(
            width, height, (float)(textWidth * scale), (float)(textHeight * scale), (float)(24 * scale), (float)(120 * scale));

        Assert.True(layout.DialSize >= 120);
        Assert.True(layout.Top + layout.DialSize <= layout.TextTop);
        Assert.True(layout.TextTop + (textHeight * scale) <= height - (120 * scale) + 1);
        Assert.True(layout.CentreX - (layout.DialSize / 2f) >= 0);
        Assert.True(layout.CentreX + (layout.DialSize / 2f) < width / 2f);
    }

    [Fact]
    public void A_Window_With_No_Room_Keeps_The_Words_And_Drops_The_Dial()
    {
        var layout = AstrolabeDialLayout.Fit(640, 360, 300, 210, 24, 120);

        Assert.Equal(0, layout.DialSize);
        Assert.Equal(layout.Top, layout.TextTop);
    }

    [Fact]
    public void Events_Are_Given_Soonest_First()
    {
        Assert.Equal("Highest in 3.0 h, 52° up · sets in 9.0 h", AstrolabeReadingText.NextEvents(Reading(30, 3, 18, 9)));
        Assert.Equal("Sets in 2.0 h · highest in 20.0 h, 52° up", AstrolabeReadingText.NextEvents(Reading(12, 20, 11, 2)));
        Assert.Equal("Rises in 5.0 h · highest in 11.0 h, 52° up", AstrolabeReadingText.NextEvents(Reading(-20, 11, 5, 17)));
    }

    [Fact]
    public void A_Target_That_Never_Crosses_The_Horizon_Is_Not_Given_A_Time_For_It()
    {
        var circumpolar = Reading(60, 4, null, null) with { HorizonClass = AstrolabeHorizonClass.Circumpolar };
        Assert.Equal("Highest in 4.0 h, 52° up · never sets", AstrolabeReadingText.NextEvents(circumpolar));

        var never = Reading(-40, 4, null, null) with
        {
            HorizonClass = AstrolabeHorizonClass.NeverRises,
            MotionState = AstrolabeMotionState.NeverRises
        };
        Assert.Equal(string.Empty, AstrolabeReadingText.NextEvents(never));
        Assert.Equal("Never rises on this plate", AstrolabeReadingText.Position(never));
    }

    [Fact]
    public void The_Position_Says_Which_Way_How_High_And_Where_It_Is_Going()
        => Assert.Equal("SE, 30° up, rising", AstrolabeReadingText.Position(Reading(30, 3, 18, 9)));

    private static AstrolabeReading Reading(double altitude, double transit, double? rise, double? set)
        => new(
            AstrolabeTarget.Fixed(AstrolabeTargetKind.Constellation, "1", "Orion", 0, 0),
            new EquatorialCoordinates(0, 0),
            135,
            altitude,
            altitude < 0 ? AstrolabeMotionState.BelowHorizon : AstrolabeMotionState.Rising,
            AstrolabeHorizonClass.Normal,
            transit,
            SiderealCycleHours: 23.9,
            TransitAltitudeDeg: 52,
            rise,
            set);
}
