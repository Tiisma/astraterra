using Vintagestory.API.Common;

namespace AstraTerra.Observation;

/// <summary>Looks for a tool the player keeps to hand rather than in it.</summary>
public static class Hotbar
{
    public static bool Any(IPlayer? player, System.Func<ItemStack, bool> isWanted)
    {
        var hotbar = player?.InventoryManager?.GetHotbarInventory();
        for (var index = 0; index < (hotbar?.Count ?? 0); index++)
        {
            if (hotbar![index]?.Itemstack is { } stack && isWanted(stack))
            {
                return true;
            }
        }

        return false;
    }
}
