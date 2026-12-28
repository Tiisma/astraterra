using AstraTerra.Astronomy;
using Xunit;

namespace AstraTerra.Tests.Astronomy;

/// <summary>The camera here is at the origin looking along -Z, with a square 90 degree view 200 pixels across.</summary>
public sealed class SkyPointerTests
{
    private static readonly double[] View = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1];
    private static readonly double[] Projection = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, -1, 0, 0, -0.2, 0];

    [Fact]
    public void Something_In_View_Is_Marked_Where_It_Is()
    {
        var pointer = Aim(5, 5, -10);

        Assert.True(pointer.InView);
        Assert.Equal(150, pointer.X, 3);
        Assert.Equal(50, pointer.Y, 3);
        Assert.Equal(Math.Sqrt(5000), pointer.CentreDistance, 3);
        Assert.Equal(45, pointer.TurnDeg, 3);
    }

    [Theory]
    [InlineData(20, 0, -10, 90)]
    [InlineData(-20, 0, -10, -90)]
    [InlineData(0, 20, -10, 0)]
    [InlineData(0, -20, -10, 180)]
    [InlineData(3, 0, 10, 90)]
    [InlineData(-3, 0, 10, -90)]
    public void Out_Of_View_It_Gives_The_Shorter_Way_Round_Even_From_Behind(double x, double y, double z, double turn)
    {
        var pointer = Aim(x, y, z);

        Assert.False(pointer.InView);
        Assert.Equal(turn, pointer.TurnDeg, 3);
        Assert.True(float.IsPositiveInfinity(pointer.CentreDistance));
    }

    [Fact]
    public void Exactly_Behind_Still_Gives_A_Direction()
        => Assert.Equal(90, Aim(0, 0, 10).TurnDeg, 3);

    private static SkyPointer Aim(double x, double y, double z)
        => SkyPointer.Aim((x, y, z), View, Projection, 200, 200);
}
