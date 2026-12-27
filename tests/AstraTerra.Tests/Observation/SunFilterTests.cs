using AstraTerra.Observation;
using Vintagestory.API.Common;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class SunFilterTests
{
    [Theory]
    [InlineData(SunFilter.AttachRole, false, true)]
    [InlineData(SunFilter.AttachRole, true, false)]
    [InlineData(SunFilter.RemoveRole, true, true)]
    [InlineData(SunFilter.RemoveRole, false, false)]
    [InlineData(null, false, true)]
    [InlineData(null, true, true)]
    public void TheGlassIsFittedOnlyOnceAndRemovedOnlyWhenPresent(string? role, bool fitted, bool expected)
    {
        Assert.Equal(expected, SunFilter.AllowsRecipe(role, fitted));
    }

    [Fact]
    public void AnInstrumentWithoutTheFlagHasNoGlass()
    {
        var stack = new ItemStack();
        Assert.False(SunFilter.IsFitted(stack));

        stack.Attributes.SetBool(SunFilter.AttributeKey, true);
        Assert.True(SunFilter.IsFitted(stack));
        Assert.False(SunFilter.IsFitted(null));
    }

    [Fact]
    public void ARecipeWithoutTheAttributeHasNoRole()
    {
        Assert.Null(SunFilter.RecipeRole(new GridRecipe()));
        Assert.Null(SunFilter.RecipeRole(null));
    }
}
