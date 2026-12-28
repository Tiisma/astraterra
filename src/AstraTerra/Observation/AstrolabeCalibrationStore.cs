using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace AstraTerra.Observation;

/// <summary>
/// Where an astrolabe keeps the latitude its plate was cut for.
/// </summary>
/// <remarks>
/// Itemstack attributes, for the same reasons the constellation journal uses them: they persist in
/// the save, they travel with the object through chests and hands and deaths, and the server syncs
/// them to every client that can see the stack. The plate belongs to the instrument, not to the
/// player holding it, so a borrowed astrolabe is still cut for someone else's sky.
/// <para>
/// An astrolabe with no plate attribute is uncalibrated rather than calibrated to the equator.
/// Zero is a real latitude, so absence has to be its own state — which is also what every astrolabe
/// that existed before this feature reads as, and what a freshly crafted one reads as.
/// </para>
/// </remarks>
public static class AstrolabeCalibrationStore
{
    public const string LatitudeAttribute = "astraterraPlateLatitude";

    /// <summary>The world day the plate was cut, kept for the HUD rather than for any calculation.</summary>
    public const string DayAttribute = "astraterraPlateDay";

    /// <summary>
    /// Marks a plate cut for a latitude somebody chose. Absent on a sighted one, which is what every
    /// plate from before there was a choice is.
    /// </summary>
    public const string WorkedOutAttribute = "astraterraPlateWorkedOut";

    /// <summary>Everything that makes up an engraving, which moves together or not at all.</summary>
    private static readonly string[] EngravingAttributes = [LatitudeAttribute, DayAttribute, WorkedOutAttribute];

    public static bool IsCalibrated(ITreeAttribute? attributes)
        => attributes?.HasAttribute(LatitudeAttribute) == true;

    public static bool IsCalibrated(ItemStack? stack)
        => IsCalibrated(stack?.Attributes);

    public static double? ReadLatitude(ITreeAttribute? attributes)
        => IsCalibrated(attributes) ? attributes!.GetDouble(LatitudeAttribute) : null;

    public static double? ReadLatitude(ItemStack? stack)
        => ReadLatitude(stack?.Attributes);

    public static double? ReadDay(ITreeAttribute? attributes)
        => attributes?.HasAttribute(DayAttribute) == true ? attributes.GetDouble(DayAttribute) : null;

    public static double? ReadDay(ItemStack? stack)
        => ReadDay(stack?.Attributes);

    public static bool IsWorkedOut(ItemStack? stack)
        => stack?.Attributes?.GetBool(WorkedOutAttribute) == true;

    /// <summary>
    /// Cuts a new plate from a sighting, replacing whatever the instrument was carrying.
    /// </summary>
    /// <remarks>
    /// Clamped because latitude is bounded and a bad value would silently break every reading taken
    /// from it: <see cref="Astronomy.CelestialMath"/> takes a sine of it, so a nonsense latitude
    /// produces a nonsense horizon rather than an error anyone could trace.
    /// </remarks>
    public static void Write(ITreeAttribute attributes, double latitudeDeg, double totalDays)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        attributes.SetDouble(LatitudeAttribute, Math.Clamp(latitudeDeg, -90.0, 90.0));
        attributes.SetDouble(DayAttribute, Math.Max(0.0, totalDays));
        attributes.RemoveAttribute(WorkedOutAttribute);
    }

    /// <summary>Cuts a plate for a latitude that was chosen, to the whole degree it was worked to.</summary>
    public static void WriteWorkedOut(ITreeAttribute attributes, int latitudeDeg, double totalDays)
    {
        Write(attributes, latitudeDeg, totalDays);
        attributes.SetBool(WorkedOutAttribute, true);
    }

    /// <summary>
    /// Trades the engravings of two stacks, blank for cut included.
    /// </summary>
    /// <remarks>
    /// The plate seated in an astrolabe is kept in the astrolabe's own attributes, so changing plates
    /// is changing what is written on each. Astrolabes from before plates were items need no conversion.
    /// </remarks>
    public static void Exchange(ITreeAttribute first, ITreeAttribute second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        foreach (var key in EngravingAttributes)
        {
            var (fromFirst, fromSecond) = (first[key], second[key]);
            Put(first, key, fromSecond);
            Put(second, key, fromFirst);
        }
    }

    /// <summary>Engraves one stack as another is, blank included, and leaves everything else on it alone.</summary>
    public static void Copy(ITreeAttribute from, ITreeAttribute to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        foreach (var key in EngravingAttributes)
        {
            Put(to, key, from[key]?.Clone());
        }
    }

    private static void Put(ITreeAttribute attributes, string key, IAttribute? value)
    {
        if (value is null)
        {
            attributes.RemoveAttribute(key);
        }
        else
        {
            attributes[key] = value;
        }
    }

    public static void Write(ItemStack stack, double latitudeDeg, double totalDays)
    {
        ArgumentNullException.ThrowIfNull(stack);

        Write(stack.Attributes, latitudeDeg, totalDays);
    }
}
