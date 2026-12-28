using AstraTerra.Astronomy;

namespace AstraTerra.Observation;

/// <summary>
/// Turns a mounted telescope with the sky, about the celestial pole, so a target stays in the eyepiece.
/// </summary>
/// <remarks>
/// Holds the point it was last set on and works out afresh where that has got to, rather than adding a
/// little to the camera each frame. Camera angles are single precision, and at the narrowest field the
/// rounding in thousands of small steps would walk the target across the view.
/// </remarks>
public readonly record struct ClockDrive(double X, double Y, double Z, double SiderealDeg)
{
    /// <summary>Sets the drive on whatever the sight points at, at this local sidereal angle.</summary>
    public static ClockDrive Engage(MountedSight sight, double siderealDeg)
    {
        var altitude = Math.PI - sight.Pitch;
        var level = Math.Cos(altitude);
        return new(level * Math.Sin(sight.Yaw), Math.Sin(altitude), level * Math.Cos(sight.Yaw), siderealDeg);
    }

    /// <summary>The sight turned to where its target is now. Once that has set, the mount holds still.</summary>
    public MountedSight Follow(MountedSight sight, double latitudeDeg, double siderealDeg)
    {
        // The same turn SkyResidualRotation gives the drawn sky: rising sidereal time carries it west.
        var turn = -(siderealDeg - SiderealDeg) * Math.PI / 180.0;
        var (poleX, poleY, poleZ) = SkyProjection.GetWorldDirection(0.0, latitudeDeg);
        var (sin, cos) = Math.SinCos(turn);
        var along = ((poleX * X) + (poleY * Y) + (poleZ * Z)) * (1.0 - cos);
        var x = (X * cos) + (((poleY * Z) - (poleZ * Y)) * sin) + (poleX * along);
        var y = (Y * cos) + (((poleZ * X) - (poleX * Z)) * sin) + (poleY * along);
        var z = (Z * cos) + (((poleX * Y) - (poleY * X)) * sin) + (poleZ * along);
        if (!double.IsFinite(y) || y < 0) return sight;

        return sight.PointedAt(
            (float)Math.Atan2(x, z),
            (float)(Math.PI - Math.Atan2(y, Math.Sqrt((x * x) + (z * z)))));
    }
}
