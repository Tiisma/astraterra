namespace AstraTerra.Astronomy;

/// <summary>
/// Which way to turn to face a point in the sky, and where it is on the screen once it is in view.
/// </summary>
/// <param name="X">Screen position, in pixels from the left. Only meaningful while <paramref name="InView"/>.</param>
/// <param name="Y">Screen position, in pixels from the top. Only meaningful while <paramref name="InView"/>.</param>
/// <param name="TurnX">Rightward part of a unit vector from the middle of the screen towards the point.</param>
/// <param name="TurnY">Downward part of the same vector.</param>
/// <param name="CentreDistance">Pixels from the middle of the screen, or infinity when out of view.</param>
public readonly record struct SkyPointer(
    bool InView,
    float X,
    float Y,
    float TurnX,
    float TurnY,
    float CentreDistance)
{
    /// <summary>Clockwise from straight up, as it is seen on the screen.</summary>
    public float TurnDeg => (float)(Math.Atan2(TurnX, -TurnY) * 180.0 / Math.PI);

    /// <param name="view">Column-major camera matrix, as the game keeps it.</param>
    /// <param name="projection">Column-major perspective matrix.</param>
    /// <remarks>
    /// The turn comes from where the point is before the perspective divide. Dividing would flip it
    /// for anything behind the camera and send the observer the long way round.
    /// </remarks>
    public static SkyPointer Aim(
        (double X, double Y, double Z) world,
        double[] view,
        double[] projection,
        float frameWidth,
        float frameHeight)
    {
        double View(int row) => (view[row] * world.X) + (view[row + 4] * world.Y) + (view[row + 8] * world.Z) + view[row + 12];

        var (x, y, z) = (View(0), View(1), View(2));
        double Clip(int row) => (projection[row] * x) + (projection[row + 4] * y) + (projection[row + 8] * z) + projection[row + 12];

        var (clipX, clipY, clipW) = (Clip(0), Clip(1), Clip(3));
        var turnX = clipX * frameWidth;
        var turnY = -clipY * frameHeight;
        var length = Math.Sqrt((turnX * turnX) + (turnY * turnY));

        // Dead ahead or exactly behind there is no nearer way round, so any will do.
        (turnX, turnY) = length < 1e-9 ? (1.0, 0.0) : (turnX / length, turnY / length);

        if (clipW <= 1e-5 || Math.Abs(clipX) > clipW || Math.Abs(clipY) > clipW)
        {
            return new SkyPointer(false, 0f, 0f, (float)turnX, (float)turnY, float.PositiveInfinity);
        }

        return new SkyPointer(
            true,
            (float)(((clipX / clipW * 0.5) + 0.5) * frameWidth),
            (float)((0.5 - (clipY / clipW * 0.5)) * frameHeight),
            (float)turnX,
            (float)turnY,
            (float)(length / clipW * 0.5));
    }
}
