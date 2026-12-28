namespace AstraTerra.Observation;

public static class AstrolabeReadingState
{
    public static bool IsReading { get; private set; }

    public static int SelectedTargetIndex { get; private set; }

    public static double ForecastHours { get; private set; }

    public static void Begin()
    {
        IsReading = true;
    }

    public static void End()
    {
        IsReading = false;
        ForecastHours = 0;
    }

    public static void Reset()
    {
        IsReading = false;
        SelectedTargetIndex = 0;
        ForecastHours = 0;
    }

    /// <param name="step">One for the next target, minus one for the one before.</param>
    public static void CycleTarget(int targetCount, int step = 1)
    {
        // Normalized first, or stepping back from an index the last book left behind would land
        // somewhere other than the target before the one being shown.
        var shown = NormalizeTargetIndex(targetCount);
        SelectedTargetIndex = targetCount <= 0
            ? 0
            : (shown + step + targetCount) % targetCount;
    }

    public static int NormalizeTargetIndex(int targetCount)
    {
        if (targetCount <= 0)
        {
            SelectedTargetIndex = 0;
            return 0;
        }

        SelectedTargetIndex %= targetCount;
        return SelectedTargetIndex;
    }

    public static void AdjustForecastHours(double deltaHours, double maximumHours)
    {
        ForecastHours = Math.Clamp(ForecastHours + deltaHours, 0, Math.Max(0, maximumHours));
    }

    /// <summary>
    /// Moves the forecast on to an event, or leaves it alone when the event is out of reach.
    /// Stopping at the limit instead would show a moment at which nothing happens.
    /// </summary>
    public static bool JumpForecast(double hoursAhead, double maximumHours)
    {
        if (ForecastHours + hoursAhead > maximumHours)
        {
            return false;
        }

        ForecastHours += hoursAhead;
        return true;
    }
}
