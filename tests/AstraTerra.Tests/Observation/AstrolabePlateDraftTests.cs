using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class AstrolabePlateDraftTests
{
    [Fact]
    public void The_Wheel_Stops_At_The_Poles_And_The_Next_Plate_Starts_Where_The_Last_Left_Off()
    {
        AstrolabePlateDraft.Reset();
        AstrolabePlateDraft.Open(engravedLatitudeDeg: null);
        Assert.Equal(0, AstrolabePlateDraft.LatitudeDeg);

        Assert.True(AstrolabePlateDraft.Turn(-85));
        Assert.True(AstrolabePlateDraft.Turn(-10));
        Assert.Equal(-90, AstrolabePlateDraft.LatitudeDeg);
        Assert.False(AstrolabePlateDraft.Turn(-1));

        AstrolabePlateDraft.Close();
        AstrolabePlateDraft.Open(engravedLatitudeDeg: null);
        Assert.Equal(-90, AstrolabePlateDraft.LatitudeDeg);

        AstrolabePlateDraft.Open(engravedLatitudeDeg: 45.3);
        Assert.Equal(45, AstrolabePlateDraft.LatitudeDeg);
        AstrolabePlateDraft.Reset();
    }

    [Fact]
    public void Progress_Shows_Only_While_Cutting()
    {
        AstrolabePlateDraft.Open(engravedLatitudeDeg: null);

        AstrolabePlateDraft.Update(hasChisel: true, isCutting: true, AstrolabePlateCutting.CutSeconds / 2f);
        Assert.Equal(0.5f, AstrolabePlateDraft.Progress, 3);

        AstrolabePlateDraft.Update(hasChisel: true, isCutting: false, elapsed: 0f);
        Assert.Equal(0f, AstrolabePlateDraft.Progress);

        AstrolabePlateDraft.Close();
        Assert.False(AstrolabePlateDraft.IsOpen);
        AstrolabePlateDraft.Reset();
    }
}
