using AstraTerra.Astronomy;
using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class ClockDriveTests
{
    /// <summary>
    /// Checked against the projection that draws the stars, not against the drive's own arithmetic:
    /// a turn about the wrong pole, or the wrong way, still looks smooth.
    /// </summary>
    [Theory]
    [InlineData(45.0, 30.0, 20.0)]
    [InlineData(45.0, -40.0, -10.0)]
    [InlineData(-35.0, 25.0, -60.0)]
    [InlineData(0.0, -50.0, 5.0)]
    [InlineData(70.0, 10.0, 89.0)]
    public void Keeps_A_Star_Within_A_Pixel_At_The_Last_Zoom_Step(double latitude, double hourAngle, double declination)
    {
        const double start = 340.0;
        var star = new EquatorialCoordinates(start - hourAngle, declination);
        var sight = SightOn(star, latitude, start);
        var drive = ClockDrive.Engage(sight, start);

        // Across the wrap at 360, in steps the size of a frame's turn and larger.
        for (var turned = 0.0; turned <= 40.0; turned += 0.37)
        {
            var now = (start + turned) % 360.0;
            sight = drive.Follow(sight, latitude, now);
            var expected = SkyProjection.GetWorldDirection(star, latitude, now);
            if (expected.Y < 0.01) break;

            var aimed = ClockDrive.Engage(sight, now);
            var off = Math.Sqrt(Math.Pow(aimed.X - expected.X, 2) + Math.Pow(aimed.Y - expected.Y, 2) + Math.Pow(aimed.Z - expected.Z, 2));

            // A 1080-line screen at the narrowest field is about 3 microradians a pixel.
            Assert.True(off < 3e-6, $"Off by {off * 1e6:0.0} microradians after {turned:0.0} degrees.");
        }
    }

    [Fact]
    public void Picks_Its_Target_Up_Again_After_It_Passes_Overhead()
    {
        // Culminates at the zenith, inside the last degree the camera cannot reach.
        var star = new EquatorialCoordinates(100.0, 45.0);
        var sight = SightOn(star, 45.0, 90.0);
        var drive = ClockDrive.Engage(sight, 90.0);

        Assert.Equal(SkyLyingPolicy.LookUpPitch, drive.Follow(sight, 45.0, 100.0).Pitch);
        var after = drive.Follow(sight, 45.0, 110.0);
        var expected = SightOn(star, 45.0, 110.0);
        Assert.Equal(expected.Yaw, after.Yaw, 4);
        Assert.Equal(expected.Pitch, after.Pitch, 4);
    }

    [Fact]
    public void Holds_Still_Once_The_Target_Has_Set()
    {
        var sight = SightOn(new EquatorialCoordinates(0.0, 0.0), 45.0, 80.0);
        var drive = ClockDrive.Engage(sight, 80.0);
        Assert.Equal(sight, drive.Follow(sight, 45.0, 120.0));
    }

    private static MountedSight SightOn(EquatorialCoordinates star, double latitude, double sidereal)
    {
        var (x, y, z) = SkyProjection.GetWorldDirection(star, latitude, sidereal);
        return new MountedSight(0, MathF.PI, 27, true).PointedAt((float)Math.Atan2(x, z), (float)(Math.PI - Math.Asin(y)));
    }
}
