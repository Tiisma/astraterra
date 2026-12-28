using System.Text.Json;
using Xunit;

namespace AstraTerra.Tests.Data;

public sealed class SextantAssetTests
{
    [Theory]
    [InlineData("sextant-simple")]
    [InlineData("sextant")]
    [InlineData("sextant-solar")]
    [InlineData("sextant-wooden")]
    public void Item_Uses_Its_Own_Model_And_Declares_Every_Texture_The_Model_Names(string code)
    {
        using var item = JsonDocument.Parse(File.ReadAllText($"assets/astraterra/itemtypes/{code}.json"));
        var root = item.RootElement;
        Assert.Equal($"item/{code}", root.GetProperty("shape").GetProperty("base").GetString());

        using var shape = JsonDocument.Parse(File.ReadAllText($"assets/astraterra/shapes/item/{code}.json"));
        var parts = shape.RootElement.GetProperty("elements").EnumerateArray().ToList();
        foreach (var face in parts.SelectMany(part => part.GetProperty("faces").EnumerateObject()))
        {
            var reference = face.Value.GetProperty("texture").GetString()!;
            Assert.True(root.GetProperty("textures").TryGetProperty(reference[1..], out _), reference);
        }
    }

    [Theory]
    [InlineData("index-mirror")]
    [InlineData("horizon-silvered")]
    [InlineData("horizon-clear")]
    [InlineData("shade-red-glass")]
    [InlineData("shade-green-glass")]
    [InlineData("shade-smoke-glass")]
    [InlineData("objective-0")]
    [InlineData("eyepiece-0")]
    public void Model_Carries_Every_Glass_The_View_Uses(string part)
    {
        using var shape = JsonDocument.Parse(File.ReadAllText("assets/astraterra/shapes/item/sextant.json"));

        Assert.Contains(
            shape.RootElement.GetProperty("elements").EnumerateArray(),
            element => element.GetProperty("name").GetString() == part);
    }

    [Theory]
    [InlineData("sextant-simple", "shade-red-glass", false)]
    [InlineData("sextant-simple", "objective-0", false)]
    [InlineData("sextant-simple", "horizon-silvered", true)]
    [InlineData("sextant-solar", "shade-sun-glass", true)]
    [InlineData("sextant", "shade-sun-glass", false)]
    public void Models_Carry_Only_The_Parts_Their_Item_Has(string code, string part, bool expected)
    {
        using var shape = JsonDocument.Parse(File.ReadAllText($"assets/astraterra/shapes/item/{code}.json"));

        Assert.Equal(expected, shape.RootElement.GetProperty("elements").EnumerateArray()
            .Any(element => element.GetProperty("name").GetString() == part));
    }

    [Theory]
    [InlineData("sextant-simple")]
    [InlineData("sextant")]
    [InlineData("sextant-solar")]
    [InlineData("sextant-wooden")]
    public void Every_Sextant_Can_Be_Crafted_And_Has_A_Name(string code)
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText($"assets/astraterra/recipes/grid/{code}.json"));
        Assert.Equal($"astraterra:{code}", recipe.RootElement.GetProperty("output").GetProperty("code").GetString());

        using var lang = JsonDocument.Parse(File.ReadAllText("assets/astraterra/lang/en.json"));
        Assert.True(lang.RootElement.TryGetProperty($"item-astraterra-{code}", out _));
        Assert.True(lang.RootElement.TryGetProperty($"itemdesc-astraterra-{code}", out _));
    }
}
