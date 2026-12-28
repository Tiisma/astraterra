using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace AstraTerra.Blocks;

/// <summary>
/// Where a handheld telescope sits on the tripod's ball head, and how it turns to follow a sight.
/// </summary>
/// <remarks>
/// Apart from the block entity so the geometry can be checked without a running game. The numbers
/// are shared with <c>tools/build_telescope_shapes.py</c>, which puts every telescope's saddle at
/// the same place so one tripod fits them all.
/// </remarks>
public static class TripodMount
{
    /// <summary>Centre of the ball head in the tripod's block, in blocks.</summary>
    public static readonly Vec3f Ball = new(0.5f, 12f / 16f, 0.5f);

    /// <summary>Foot of the saddle in every telescope's own model, in blocks.</summary>
    public static readonly Vec3f Saddle = new(7f / 16f, 6.8f / 16f, 9.75f / 16f);

    /// <summary>Turns a telescope modelled along +X, objective first, to look where the sight does.</summary>
    /// <remarks>
    /// The game's pitch is a half turn at the horizon and falls towards a quarter turn overhead.
    /// Read the calls bottom to top: the last one written is the first applied to the model.
    /// </remarks>
    public static float[] Matrix(MountedSight sight)
        => Matrixf.Create()
            .Translate(Ball.X, Ball.Y, Ball.Z)
            .RotateY(sight.Yaw - (MathF.PI / 2f))
            .RotateZ(MathF.PI - sight.Pitch)
            .Translate(-Saddle.X, -Saddle.Y, -Saddle.Z)
            .Values;
}
