using Vintagestory.API.Common;

namespace AstraTerra.Observation;

/// <summary>
/// Smoked glass fitted on a hand-held telescope. It stops the sun from dazzling and, in exchange,
/// leaves almost nothing to see at night. The sextant needs none: its own tinted shades do the job.
/// </summary>
/// <remarks>
/// <para>
/// AstraTerra ships neither the glass nor the grid recipes that fit and remove it: another mod adds
/// them, and AstraTerra only reads one attribute on the telescope and checks each recipe against it. A recipe says
/// which way it goes with <c>"attributes": { "astraterraSunFilter": "attach" }</c> or
/// <c>"remove"</c>.
/// </para>
/// <para>
/// Fitting copies the instrument's attributes onto the new one with the recipe's own
/// <c>copyAttributesFrom</c> (<c>RecipeBase.GenerateOutputStack</c>) and adds the flag from the
/// output's attributes. Removing keeps the instrument in the grid as a tool that costs no
/// durability, outputs the glass, and clears the flag when the grid consumes its ingredients.
/// </para>
/// </remarks>
public static class SunFilter
{
    /// <summary>The flag on the instrument's item stack.</summary>
    public const string AttributeKey = "astraterra:sunfilter";

    /// <summary>The recipe attribute that says whether a grid recipe fits or removes the glass.</summary>
    public const string RecipeAttributeKey = "astraterraSunFilter";

    public const string AttachRole = "attach";
    public const string RemoveRole = "remove";

    public static bool IsFitted(ItemStack? stack) => stack?.Attributes?.GetBool(AttributeKey) == true;

    /// <summary>"attach", "remove", or null for any other recipe.</summary>
    public static string? RecipeRole(IRecipeBase? recipe)
    {
        var attributes = (recipe as RecipeBase)?.Attributes;
        if (attributes is null || !attributes[RecipeAttributeKey].Exists)
        {
            return null;
        }

        return attributes[RecipeAttributeKey].AsString();
    }

    /// <summary>
    /// Whether this instrument may go into this recipe: the glass can only be fitted where there is
    /// none, and only removed where there is one. Every other recipe is left alone.
    /// </summary>
    public static bool AllowsRecipe(string? role, bool fitted) => role switch
    {
        AttachRole => !fitted,
        RemoveRole => fitted,
        _ => true
    };

    public static bool MatchesForCrafting(ItemStack? inputStack, IRecipeBase? recipe)
        => AllowsRecipe(RecipeRole(recipe), IsFitted(inputStack));

    /// <summary>Clears the flag on the instrument left in the grid by a removal recipe.</summary>
    public static void OnConsumedByCrafting(ItemSlot? slot, IRecipeBase? recipe)
    {
        if (slot?.Itemstack is not { } stack || RecipeRole(recipe) != RemoveRole)
        {
            return;
        }

        stack.Attributes.RemoveAttribute(AttributeKey);
        slot.MarkDirty();
    }
}
