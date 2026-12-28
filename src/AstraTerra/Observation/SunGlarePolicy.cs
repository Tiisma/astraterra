namespace AstraTerra.Observation;

/// <summary>
/// The server's word on sun glare for this session. Off until the server says otherwise, so a
/// server without the setting never dazzles anyone.
/// </summary>
public static class SunGlarePolicy
{
    public static bool ServerEnabled { get; set; }

    public static void Reset() => ServerEnabled = false;
}
