using AstraTerra.Astronomy;

namespace AstraTerra.Client.Rendering;

/// <summary>What the astrolabe says in words beside the dial: where the target is, and what it does next.</summary>
public static class AstrolabeReadingText
{
    public static string Position(AstrolabeReading reading)
    {
        if (reading.MotionState is AstrolabeMotionState.NeverRises)
        {
            return "Never rises on this plate";
        }

        if (reading.MotionState is AstrolabeMotionState.BelowHorizon)
        {
            return "Below the horizon";
        }

        var motion = reading.MotionState switch
        {
            AstrolabeMotionState.Rising => "rising",
            AstrolabeMotionState.Culminating => "near its highest",
            _ => "sinking"
        };
        return $"{AstrolabeService.CompassPoint(reading.AzimuthDeg)}, {reading.AltitudeDeg:0}° up, {motion}";
    }

    /// <summary>The next events, soonest first, so the first thing said is the first thing to happen.</summary>
    public static string NextEvents(AstrolabeReading reading)
    {
        var highest = (Hours: reading.HoursUntilTransit, Text: $"highest {When(reading.HoursUntilTransit)}, {reading.TransitAltitudeDeg:0}° up");
        switch (reading.HorizonClass)
        {
            case AstrolabeHorizonClass.NeverRises:
                return string.Empty;
            case AstrolabeHorizonClass.Circumpolar:
                return Sentence($"{highest.Text} · never sets");
        }

        var events = new List<(double Hours, string Text)> { highest };
        if (reading.AltitudeDeg < 0 && reading.HoursUntilRise is { } rise)
        {
            events.Add((rise, $"rises {When(rise)}"));
        }
        else if (reading.AltitudeDeg >= 0 && reading.HoursUntilSet is { } set)
        {
            events.Add((set, $"sets {When(set)}"));
        }

        return Sentence(string.Join(" · ", events.OrderBy(entry => entry.Hours).Select(entry => entry.Text)));
    }

    private static string When(double hours) => hours < 0.05 ? "now" : $"in {hours:0.0} h";

    private static string Sentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
