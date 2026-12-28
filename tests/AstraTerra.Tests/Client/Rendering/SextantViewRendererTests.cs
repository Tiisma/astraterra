using AstraTerra.Client.Rendering;
using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Client.Rendering;

public sealed class SextantViewRendererTests
{
    /// <summary>
    /// The point of the instrument: a body at the arm's altitude is drawn in the mirror exactly
    /// where the horizon is drawn beside it, however the observer happens to be holding the sextant.
    /// </summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(5.0)]
    [InlineData(-6.0)]
    public void Body_At_The_Arms_Angle_Lands_On_The_Horizon_Line(double directAltitude)
    {
        const double focal = 4.0;
        const double height = 1080.0;
        var sight = new SextantSight(37.0);
        var aboveMirrorAxis = 37.0 - sight.MirrorAltitudeDeg(directAltitude);
        var bodyY = -Math.Tan(aboveMirrorAxis * Math.PI / 180.0) * focal * height / 2.0;

        Assert.Equal(bodyY, SextantViewRenderer.HorizonOffsetPixels(directAltitude, focal, height), 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Each_Half_Stays_On_Its_Side_And_Reads_The_Screen_Upright(bool rightHalf)
    {
        var mesh = SextantViewRenderer.BuildHalfDisc(rightHalf);

        Assert.Equal(mesh.VerticesCount - 2, mesh.IndicesCount / 3);
        for (var i = 0; i < mesh.VerticesCount; i++)
        {
            var (x, y) = (mesh.xyz[i * 3], mesh.xyz[(i * 3) + 1]);
            Assert.True(rightHalf ? x >= -1e-6 : x <= 1e-6);
            Assert.Equal((x + 1f) / 2f, mesh.Uv[i * 2], 5);
            Assert.Equal((1f - y) / 2f, mesh.Uv[(i * 2) + 1], 5);
        }
    }

    [Fact]
    public void Frame_Is_Open_Over_Both_Views_And_Solid_At_The_Rim()
    {
        const int size = 400;
        var pixels = SextantViewRenderer.PaintFrame(size, 180f);
        int Alpha(int x, int y) => (int)((uint)pixels[(y * size) + x] >> 24);

        Assert.Equal(0, Alpha(120, 200));
        Assert.Equal(0, Alpha(280, 200));
        Assert.True(Alpha(200, 200) > 0);
        Assert.Equal(255, Alpha(10, 200));
        Assert.Equal(0, Alpha(0, 0));
    }

    /// <summary>The hotbar and status bars are drawn over the bottom of the screen, and hid this once.</summary>
    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1280, 720)]
    [InlineData(2560, 1080)]
    public void Hint_Fits_In_The_Margin_Beside_The_View(int width, int height)
    {
        var aperture = new SextantEyepiece(width, height);
        const float hintWidth = 296f;
        var left = SextantViewRenderer.HintLeft(aperture, hintWidth);

        Assert.True(left >= 8f);
        Assert.True(left + hintWidth <= (width - aperture.Size) / 2f);
    }

    [Fact]
    public void Hint_Offers_Shades_Only_Where_There_Are_Some()
    {
        Assert.Contains("shade", SextantViewRenderer.HintText(SextantOptics.Brass));
        Assert.DoesNotContain("shade", SextantViewRenderer.HintText(SextantOptics.Brass with { Shades = [] }));
    }
}
