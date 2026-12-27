using System.Text.Json;
using AstraTerra.Client.Observation;
using Xunit;

namespace AstraTerra.Tests.Data;

public sealed class InspectStarNumberTests
{
    [Fact]
    public void Lang_Has_The_Star_Number_Label()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(RepositoryRoot, "assets/astraterra/lang/en.json")));

        Assert.Equal("Star {0}", document.RootElement.GetProperty("astraterra:inspect-star-number").GetString());
    }

    [Fact]
    public void The_Inspect_Hint_Says_A_Star_Can_Be_Read()
        => Assert.Contains("read its number", TelescopeObservationState.ModeHint(ObservationMode.Inspect));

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
