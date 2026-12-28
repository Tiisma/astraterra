namespace AstraTerra.Observation;

/// <summary>
/// The plate the local player is looking at and the latitude they are choosing for it, for the HUD.
/// </summary>
/// <remarks>
/// Client-only and process-wide, like <see cref="AstrolabeCalibrationState"/>, so everything reaching
/// it must pass <see cref="LocalObservationGate"/> first.
/// </remarks>
public static class AstrolabePlateDraft
{
    public static bool IsOpen { get; private set; }

    /// <summary>
    /// Whole degrees: this plate is worked out rather than measured, and that is as finely as it is
    /// worked. Kept between plates, so a second one starts from the last.
    /// </summary>
    public static int LatitudeDeg { get; private set; }

    public static bool IsCutting { get; private set; }

    /// <summary>0 to 1 across <see cref="AstrolabePlateCutting.CutSeconds"/>.</summary>
    public static float Progress { get; private set; }

    public static bool HasChisel { get; private set; }

    /// <param name="engravedLatitudeDeg">What the plate already says, which the next one then starts from.</param>
    public static void Open(double? engravedLatitudeDeg)
    {
        IsOpen = true;
        if (engravedLatitudeDeg is { } latitude && double.IsFinite(latitude))
        {
            LatitudeDeg = Clamp((int)Math.Round(latitude));
        }
    }

    public static void Update(bool hasChisel, bool isCutting, float elapsed)
    {
        HasChisel = hasChisel;
        IsCutting = isCutting;
        Progress = isCutting ? Math.Clamp(elapsed / AstrolabePlateCutting.CutSeconds, 0f, 1f) : 0f;
    }

    /// <returns>Whether the latitude moved, which it does not at a pole.</returns>
    public static bool Turn(int degrees)
    {
        var before = LatitudeDeg;
        LatitudeDeg = Clamp(before + degrees);
        return LatitudeDeg != before;
    }

    public static void Close()
    {
        IsOpen = false;
        Update(hasChisel: false, isCutting: false, elapsed: 0f);
    }

    public static void Reset()
    {
        Close();
        LatitudeDeg = 0;
    }

    private static int Clamp(int latitude)
        => Math.Clamp(latitude, -AstrolabePlateCutting.PoleDeg, AstrolabePlateCutting.PoleDeg);
}
