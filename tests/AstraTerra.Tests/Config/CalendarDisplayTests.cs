using System.Text.Json;
using AstraTerra.Config;
using Xunit;

namespace AstraTerra.Tests.Config;

public sealed class CalendarDisplayTests
{
    [Theory]
    [InlineData("full", CalendarDisplay.Full)]
    [InlineData("VANILLA", CalendarDisplay.Full)]
    [InlineData(" clock ", CalendarDisplay.Clock)]
    [InlineData("hour", CalendarDisplay.Clock)]
    [InlineData("none", CalendarDisplay.None)]
    [InlineData("off", CalendarDisplay.None)]
    public void TryParse_Accepts_Supported_Calendar_Values(string value, CalendarDisplay expected)
    {
        var parsed = CalendarDisplayParser.TryParse(value, out var display);

        Assert.True(parsed);
        Assert.Equal(expected, display);
    }

    [Fact]
    public void ParseOrDefault_Leaves_Vanilla_Alone_When_The_Value_Is_Unknown()
    {
        Assert.False(CalendarDisplayParser.TryParse("sundial", out _));
        Assert.Equal(CalendarDisplay.Full, CalendarDisplayParser.ParseOrDefault("sundial"));
    }

    [Fact]
    public void A_Fresh_Config_Shows_The_Whole_Vanilla_Calendar()
    {
        Assert.Equal(CalendarDisplay.Full, new AstraTerraConfig().GetCalendarDisplay());
    }

    [Theory]
    [InlineData(CalendarDisplay.Full, true, true)]
    [InlineData(CalendarDisplay.Clock, false, true)]
    [InlineData(CalendarDisplay.None, false, false)]
    public void Each_Mode_Keeps_The_Parts_It_Names(CalendarDisplay display, bool date, bool hour)
    {
        Assert.Equal(date, CalendarDisplayParser.ShowsDate(display));
        Assert.Equal(hour, CalendarDisplayParser.ShowsHour(display));
    }

    [Theory]
    [InlineData(CalendarDisplay.Full, "full")]
    [InlineData(CalendarDisplay.Clock, "clock")]
    [InlineData(CalendarDisplay.None, "none")]
    public void ToConfigValue_Round_Trips(CalendarDisplay display, string expected)
    {
        Assert.Equal(expected, CalendarDisplayParser.ToConfigValue(display));
        Assert.Equal(display, CalendarDisplayParser.ParseOrDefault(expected));
    }

    [Fact]
    public void A_Default_Server_Leaves_Every_Client_On_Its_Own_Calendar_Display()
    {
        var config = new AstraTerraConfig();

        Assert.Equal(string.Empty, config.ServerDefaultCalendarDisplay);
        Assert.False(config.ServerLocksCalendarDisplay);
        Assert.True(config.TryChooseCalendarDisplay(CalendarDisplay.Clock));
    }

    [Fact]
    public void A_Server_Lock_Overrides_The_Players_Own_Calendar_Choice_For_The_Session()
    {
        var config = new AstraTerraConfig { CalendarDisplay = "full", CalendarDisplayChosen = true };

        config.ApplyServerCalendarDisplay("none", locked: true);
        Assert.False(config.TryChooseCalendarDisplay(CalendarDisplay.Clock));
        Assert.Equal(CalendarDisplay.None, config.GetCalendarDisplay());
        Assert.Equal("full", config.CalendarDisplay);

        config.ApplyServerCalendarDisplay(null, locked: false);
        Assert.Equal(CalendarDisplay.Full, config.GetCalendarDisplay());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Saving_An_Unrelated_Setting_Preserves_The_Local_Calendar(bool locked)
    {
        var config = new AstraTerraConfig { CalendarDisplay = "full" };
        config.ApplyServerCalendarDisplay("none", locked);
        Assert.Equal(CalendarDisplay.None, config.GetCalendarDisplay());

        config.SkyGridMode = "horizontal";
        var saved = JsonSerializer.Serialize(config);
        var reloaded = JsonSerializer.Deserialize<AstraTerraConfig>(saved)!;
        Assert.Equal("horizontal", reloaded.SkyGridMode);
        Assert.Equal("full", reloaded.CalendarDisplay);
        Assert.False(reloaded.CalendarDisplayChosen);
        Assert.Equal(CalendarDisplay.Full, reloaded.GetCalendarDisplay());
        Assert.True(reloaded.TryChooseCalendarDisplay(CalendarDisplay.Clock));

        config.ApplyServerCalendarDisplay(null, locked: false);
        Assert.Equal(CalendarDisplay.Full, config.GetCalendarDisplay());
    }

    [Fact]
    public void A_Player_Choice_Replaces_The_Default_And_Survives_Future_Defaults()
    {
        var config = new AstraTerraConfig();
        config.ApplyServerCalendarDisplay("none", locked: false);
        Assert.True(config.TryChooseCalendarDisplay(CalendarDisplay.Clock));
        Assert.Equal(CalendarDisplay.Clock, config.GetCalendarDisplay());
        Assert.True(config.CalendarDisplayChosen);
        Assert.Equal("clock", config.CalendarDisplay);

        config.ApplyServerCalendarDisplay("full", locked: false);
        Assert.Equal(CalendarDisplay.Clock, config.GetCalendarDisplay());
    }
}
