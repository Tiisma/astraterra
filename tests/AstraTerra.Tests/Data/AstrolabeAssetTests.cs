using System.Text.Json;
using AstraTerra.Client.Rendering;
using Xunit;

namespace AstraTerra.Tests.Data;

public sealed class AstrolabeAssetTests
{
    [Fact]
    public void Calibrated_Astrolabe_Has_Its_Own_Model_With_A_Separate_Blank_Plate()
    {
        using var item = Json("itemtypes/calibrated-astrolabe.json");
        using var shape = Json("shapes/item/astrolabe.json");

        Assert.Equal("AstraTerra.Items.ItemAstrolabe", item.RootElement.GetProperty("class").GetString());
        Assert.Equal("astraterra:item/astrolabe", item.RootElement.GetProperty("shape").GetProperty("base").GetString());
        Assert.Equal(
            "astraterra:item/astrolabe/plate-blank",
            shape.RootElement.GetProperty("textures").GetProperty(AstrolabeMeshes.PlateTexture).GetString());

        var plate = shape.RootElement.GetProperty("elements").EnumerateArray()
            .Where(element => element.GetProperty("faces").EnumerateObject()
                .Any(face => face.Value.GetProperty("texture").GetString() == "#" + AstrolabeMeshes.PlateTexture))
            .ToArray();
        Assert.NotEmpty(plate);
        Assert.All(plate, element => Assert.StartsWith("plate-", element.GetProperty("name").GetString()));
    }

    [Fact]
    public void A_Plate_Is_Its_Own_Item_And_Never_Stacks_Because_Each_May_Be_Engraved_Differently()
    {
        using var item = Json("itemtypes/astrolabe-plate.json");
        using var shape = Json("shapes/item/astrolabe-plate.json");

        Assert.Equal("AstraTerra.Items.ItemAstrolabePlate", item.RootElement.GetProperty("class").GetString());
        Assert.Equal("astraterra:item/astrolabe-plate", item.RootElement.GetProperty("shape").GetProperty("base").GetString());
        Assert.Equal(1, item.RootElement.GetProperty("maxstacksize").GetInt32());
        Assert.Equal(
            "astraterra:item/astrolabe/plate-blank",
            shape.RootElement.GetProperty("textures").GetProperty(AstrolabeMeshes.PlateTexture).GetString());
    }

    [Theory]
    [InlineData("calibrated-astrolabe")]
    [InlineData("astrolabe-plate")]
    public void Every_Latitude_Has_An_Engraving_The_Item_Ships(string code)
    {
        using var item = Json($"itemtypes/{code}.json");
        var textures = item.RootElement.GetProperty("textures");

        for (var latitude = -90; latitude <= 90; latitude++)
        {
            var engraving = AstrolabeMeshes.Engraving(latitude);

            Assert.NotNull(engraving);
            var path = textures.GetProperty(engraving).GetProperty("base").GetString()!.Split(':')[1];
            Assert.True(File.Exists(Path.Combine(Assets, "textures", path + ".png")), path);
        }
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(double.NaN, null)]
    [InlineData(0.0, "plate-0")]
    [InlineData(7.4, "plate-0")]
    [InlineData(7.6, "plate-15")]
    [InlineData(-44.0, "plate-45")]
    [InlineData(90.0, "plate-90")]
    public void A_Cut_Plate_Shows_The_Nearest_Engraving_And_A_Blank_One_Shows_None(double? latitude, string? expected)
        => Assert.Equal(expected, AstrolabeMeshes.Engraving(latitude));

    [Fact]
    public void Calibration_Recipe_Consumes_Only_The_Vanilla_Astrolabe_Clutter_Type()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(RepositoryRoot, "assets/astraterra/recipes/grid/calibrated-astrolabe.json")));
        var ingredients = document.RootElement.GetProperty("ingredients");
        var astrolabe = ingredients.GetProperty("A");
        var output = document.RootElement.GetProperty("output");

        Assert.Equal("block", astrolabe.GetProperty("type").GetString());
        Assert.Equal("game:clutter", astrolabe.GetProperty("code").GetString());
        Assert.Equal("astrolabe", astrolabe.GetProperty("attributes").GetProperty("type").GetString());
        Assert.Equal("astraterra:calibrated-astrolabe", output.GetProperty("code").GetString());
    }

    /// <summary>One ingot is 42 voxels, and the game lets a helve hammer work any recipe named "plate".</summary>
    [Fact]
    public void A_Plate_Is_Forged_By_Hand_From_A_Single_Brass_Ingot()
    {
        using var recipe = Json("recipes/smithing/astrolabe-plate.json");
        var root = recipe.RootElement;
        var layer = Assert.Single(root.GetProperty("pattern").EnumerateArray())
            .EnumerateArray().Select(row => row.GetString()!).ToArray();

        Assert.Equal("game:ingot-brass", root.GetProperty("ingredient").GetProperty("code").GetString());
        Assert.Equal("astraterra:astrolabe-plate", root.GetProperty("output").GetProperty("code").GetString());
        Assert.NotEqual("plate", root.GetProperty("name").GetString());

        // 1.23 asks for one on every smithing recipe, unique and never changed once released.
        Assert.Equal("astraterra-astrolabe-plate", root.GetProperty("code").GetString());
        Assert.Single(layer.Select(row => row.Length).Distinct());
        Assert.InRange(layer.Sum(row => row.Count(voxel => voxel == '#')), 1, 42);
    }

    [Theory]
    [InlineData("calibrated-astrolabe", "game:metalplate-brass")]
    [InlineData("calibrated-astrolabe-plate", "astraterra:astrolabe-plate")]
    public void Either_Plate_Restores_A_Ruined_Astrolabe(string recipe, string plate)
    {
        using var document = Json($"recipes/grid/{recipe}.json");
        var root = document.RootElement;

        Assert.Equal(plate, root.GetProperty("ingredients").GetProperty("P").GetProperty("code").GetString());
        Assert.Equal("astrolabe", root.GetProperty("ingredients").GetProperty("A")
            .GetProperty("attributes").GetProperty("type").GetString());
        Assert.Equal("astraterra:calibrated-astrolabe", root.GetProperty("output").GetProperty("code").GetString());
    }

    private static string Assets => Path.Combine(RepositoryRoot, "assets/astraterra");

    private static JsonDocument Json(string path) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Assets, path)));

    private static string RepositoryRoot
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AstraTerra.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new DirectoryNotFoundException("Could not locate repository root.");
        }
    }
}
