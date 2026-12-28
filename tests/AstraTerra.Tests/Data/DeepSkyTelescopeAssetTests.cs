using System.Text.Json;
using AstraTerra.Blocks;
using Xunit;

namespace AstraTerra.Tests.Data;

public sealed class DeepSkyTelescopeAssetTests
{
    [Fact]
    public void Recipe_Builds_A_Supported_Block_With_An_Interactive_Mount_And_Resolvable_Model()
    {
        const string assets = "assets/astraterra/";
        using var recipe = JsonDocument.Parse(File.ReadAllText(assets + "recipes/grid/deep-sky-telescope.json"));
        using var block = JsonDocument.Parse(File.ReadAllText(assets + "blocktypes/deep-sky-telescope.json"));
        var root = block.RootElement;
        var output = recipe.RootElement.GetProperty("output");
        Assert.Equal("block", output.GetProperty("type").GetString());
        Assert.Equal("astraterra:" + root.GetProperty("code").GetString(), output.GetProperty("code").GetString());
        Assert.Equal(typeof(BlockDeepSkyTelescope).FullName, root.GetProperty("class").GetString());
        // By name: the class derives from the survival mod, which is not loaded under test.
        Assert.Equal("AstraTerra.Blocks.BlockEntityDeepSkyTelescope", root.GetProperty("entityClass").GetString());
        Assert.Contains(root.GetProperty("behaviors").EnumerateArray(), b => b.GetProperty("name").GetString() == "Unstable");
        Assert.True(root.GetProperty("creativeinventory").TryGetProperty("astraterra", out _));

        var model = root.GetProperty("shape").GetProperty("base").GetString();
        using var shape = JsonDocument.Parse(File.ReadAllText(assets + "shapes/" + model + ".json"));
        var parts = shape.RootElement.GetProperty("elements").EnumerateArray().ToList();
        Assert.NotEmpty(parts);
        foreach (var face in parts.SelectMany(part => part.GetProperty("faces").EnumerateObject()))
        {
            var reference = face.Value.GetProperty("texture").GetString()!;
            Assert.True(root.GetProperty("textures").TryGetProperty(reference[1..], out _), reference);
        }
    }
}
