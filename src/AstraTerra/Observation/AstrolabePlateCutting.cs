using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace AstraTerra.Observation;

/// <summary>
/// Cutting a plate for a latitude its maker chose, with a chisel and no sky.
/// </summary>
/// <remarks>
/// Both sides run the same clock, each on its own copy of the entity. The client's is for the dial;
/// the server's decides. The client says which latitude it is cutting when it starts, and the server
/// counts from there, so being told a latitude is never the same as being told it is finished.
/// </remarks>
public static class AstrolabePlateCutting
{
    /// <summary>Longer than sighting, which has to wait for a night and a clear view of it.</summary>
    public const float CutSeconds = 10f;

    public const int PoleDeg = 90;

    private const string FromAttribute = "astraterraPlateCutFrom";
    private const string RequestAttribute = "astraterraPlateCutLatitude";

    public static bool HasChisel(IPlayer? player)
        => Hotbar.Any(player, stack => stack.Collectible?.Tool == EnumTool.Chisel);

    /// <summary>How long the cut has been going, or zero while there is none.</summary>
    /// <param name="started">Whether this is the step it began on, or began again on.</param>
    public static float Step(ITreeAttribute attributes, float secondsUsed, bool cutting, out bool started)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        started = false;
        if (!cutting)
        {
            Restart(attributes);
            return 0f;
        }

        if (!attributes.HasAttribute(FromAttribute))
        {
            attributes.SetFloat(FromAttribute, secondsUsed);
            started = true;
        }

        return Math.Max(0f, secondsUsed - attributes.GetFloat(FromAttribute));
    }

    /// <summary>Counts from nothing again, as a change of latitude halfway through has to.</summary>
    public static void Restart(ITreeAttribute? attributes)
        => attributes?.RemoveAttribute(FromAttribute);

    public static void Clear(ITreeAttribute? attributes)
    {
        Restart(attributes);
        attributes?.RemoveAttribute(RequestAttribute);
    }

    /// <summary>Takes down the latitude a player has set out to cut, and starts their time again.</summary>
    /// <returns>False when it is not a latitude, or the stack is not a plate waiting to be cut.</returns>
    public static bool Request(ITreeAttribute attributes, ItemStack? plate, int latitudeDeg)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        if (plate is null || AstrolabeCalibrationStore.IsCalibrated(plate) || latitudeDeg is < -PoleDeg or > PoleDeg)
        {
            return false;
        }

        attributes.SetInt(RequestAttribute, latitudeDeg);
        Restart(attributes);
        return true;
    }

    /// <summary>Engraves the plate once the time is up. The server's to call.</summary>
    public static bool TryFinish(ItemSlot slot, ITreeAttribute attributes, float elapsed, double totalDays)
    {
        ArgumentNullException.ThrowIfNull(slot);
        ArgumentNullException.ThrowIfNull(attributes);

        if (elapsed < CutSeconds
            || !attributes.HasAttribute(RequestAttribute)
            || slot.Itemstack is not { } plate
            || AstrolabeCalibrationStore.IsCalibrated(plate))
        {
            return false;
        }

        AstrolabeCalibrationStore.WriteWorkedOut(plate.Attributes, attributes.GetInt(RequestAttribute), totalDays);
        Clear(attributes);
        slot.MarkDirty();
        return true;
    }
}
