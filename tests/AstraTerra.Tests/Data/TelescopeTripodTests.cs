using System.Text.Json;
using AstraTerra.Blocks;
using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Data;

public sealed class TelescopeTripodTests
{
    private const string Assets = "assets/astraterra/";

    [Fact]
    public void Recipe_Builds_The_Registered_Block()
    {
        using var recipe = Read("recipes/grid/telescope-tripod.json");
        using var block = Read("blocktypes/telescope-tripod.json");
        var root = block.RootElement;

        Assert.Equal("astraterra:" + root.GetProperty("code").GetString(),
            recipe.RootElement.GetProperty("output").GetProperty("code").GetString());
        Assert.Equal(typeof(BlockTelescopeTripod).FullName, root.GetProperty("class").GetString());

        // By name: the class derives from the survival mod, which is not loaded under test.
        Assert.Equal("AstraTerra.Blocks.BlockEntityTelescopeTripod", root.GetProperty("entityClass").GetString());
    }

    [Fact]
    public void Clock_Recipe_Builds_The_Registered_Item()
    {
        using var recipe = Read("recipes/grid/clock-drive.json");
        using var item = Read("itemtypes/clock-drive.json");
        Assert.Equal("astraterra:" + item.RootElement.GetProperty("code").GetString(),
            recipe.RootElement.GetProperty("output").GetProperty("code").GetString());
        Assert.Equal(typeof(AstraTerra.Items.ItemClockDrive).FullName, item.RootElement.GetProperty("class").GetString());
    }

    [Theory]
    [InlineData("blocktypes/telescope-tripod.json")]
    [InlineData("itemtypes/clock-drive.json")]
    [InlineData("itemtypes/brass-telescope.json")]
    [InlineData("itemtypes/precision-telescope.json")]
    public void Every_Face_Has_A_Texture(string type)
    {
        using var definition = Read(type);
        var textures = definition.RootElement.GetProperty("textures");
        using var shape = Read("shapes/" + definition.RootElement.GetProperty("shape").GetProperty("base").GetString() + ".json");
        foreach (var face in shape.RootElement.GetProperty("elements").EnumerateArray()
                     .SelectMany(part => part.GetProperty("faces").EnumerateObject()))
        {
            var reference = face.Value.GetProperty("texture").GetString()!;
            Assert.True(textures.TryGetProperty(reference[1..], out _), reference);
        }
    }

    [Fact]
    public void Each_Tier_Has_Its_Own_Model()
    {
        using var brass = Read("itemtypes/brass-telescope.json");
        using var precision = Read("itemtypes/precision-telescope.json");
        Assert.NotEqual(
            brass.RootElement.GetProperty("shape").GetProperty("base").GetString(),
            precision.RootElement.GetProperty("shape").GetProperty("base").GetString());
    }

    /// <summary>The model lies along +X, and has to end up along the camera's own line of sight.</summary>
    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1f, 0.5f)]
    [InlineData(2.5f, 1.2f)]
    [InlineData(5f, 1.55f)]
    public void The_Mounted_Telescope_Points_Where_The_Observer_Looks(float yaw, float altitude)
    {
        var matrix = TripodMount.Matrix(new MountedSight(yaw, MathF.PI - altitude, 1));

        // Column major: the first column is where the model's +X goes.
        Assert.Equal(MathF.Cos(altitude) * MathF.Sin(yaw), matrix[0], 4);
        Assert.Equal(MathF.Sin(altitude), matrix[1], 4);
        Assert.Equal(MathF.Cos(altitude) * MathF.Cos(yaw), matrix[2], 4);

        // The saddle stays on the ball however the telescope turns.
        float Placed(int row) => (matrix[row] * TripodMount.Saddle.X) + (matrix[4 + row] * TripodMount.Saddle.Y)
            + (matrix[8 + row] * TripodMount.Saddle.Z) + matrix[12 + row];
        Assert.Equal(TripodMount.Ball.X, Placed(0), 4);
        Assert.Equal(TripodMount.Ball.Y, Placed(1), 4);
        Assert.Equal(TripodMount.Ball.Z, Placed(2), 4);
    }

    private static JsonDocument Read(string path) => JsonDocument.Parse(File.ReadAllText(Assets + path));
}
