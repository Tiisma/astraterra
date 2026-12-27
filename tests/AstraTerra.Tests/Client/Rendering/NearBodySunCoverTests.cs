using Xunit;

namespace AstraTerra.Tests.Client.Rendering;

public sealed class NearBodySunCoverTests
{
    [Fact]
    public void A_Body_Hides_The_Drawn_Sun_In_Its_Own_Shape()
    {
        var root = RepositoryRoot();
        var shader = File.ReadAllText(Path.Combine(root, "assets", "astraterra", "shaders", "astranearbody.fsh"));
        var pass = File.ReadAllText(Path.Combine(root, "src", "AstraTerra", "Client", "Rendering", "NearBodySpherePass.cs"));

        Assert.Contains("opacity = max(opacity,drawnSun(ray));", shader);
        Assert.Contains("return texture(sunTex,st).a;", shader);
        Assert.Contains("environment/sun.png", pass);
        Assert.Contains("program.BindTexture2D(\"sunTex\", sunTexture, 2);", pass);

        // The game's sun quad: 256 pixels scaled by 0.04, 50 blocks away.
        Assert.Equal(256 * 0.04 / 2.0 / 50.0, 0.1024, 6);
        Assert.Contains("(2.0*.1024)", shader);

        // Without the texture, a disc within 3.2 degrees of the centre, fading out by 4.
        Assert.Contains("return smoothstep(.997564,.998441,d);", shader);
        Assert.Equal(Math.Cos(3.2 * Math.PI / 180.0), 0.998441, 6);
        Assert.Equal(Math.Cos(4.0 * Math.PI / 180.0), 0.997564, 6);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AstraTerra.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not locate repository root.");
    }
}
