using AstraTerra.Items;
using AstraTerra.Observation;
using Vintagestory.API.Common;

namespace AstraTerra.Blocks;

/// <summary>A tripod, the one handheld telescope standing on it, and where that telescope points.</summary>
public sealed class BlockEntityTelescopeTripod() : BlockEntityTelescopeMount("telescopetripod")
{
    public override TelescopeOptics? Optics => (Part?.Collectible as ItemTelescope)?.Optics;

    public override bool HasClockDrive => false;

    /// <summary>Points a newly placed tripod the way the player who placed it is facing.</summary>
    public void FaceTowards(float yaw)
    {
        Sight = MountedSight.Initial(yaw);
        MarkDirty(true);
    }

    protected override bool Accepts(CollectibleObject part) => part is ItemTelescope;

    protected override float[][] genTransformationMatrices()
        => [TripodMount.Matrix(Sight ?? MountedSight.Initial(0))];
}
