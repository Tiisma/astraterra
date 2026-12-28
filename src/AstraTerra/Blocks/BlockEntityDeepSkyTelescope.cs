using AstraTerra.Items;
using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace AstraTerra.Blocks;

/// <summary>The large telescope on its own mount, which a clock can be fitted to.</summary>
public sealed class BlockEntityDeepSkyTelescope() : BlockEntityTelescopeMount("deepskytelescope")
{
    // The clock is modelled about the middle of its block with its shaft along X. This puts the
    // shaft on the free end of the mount's axle; see "axle" in shapes/block/deep-sky-telescope.json.
    private static readonly float[] OnAxle = Matrixf.Create().Translate(-4.6f / 16f, 2f / 16f, 0f).Values;

    public override TelescopeOptics? Optics => TelescopeOptics.DeepSky;

    public override bool HasClockDrive => Part is not null;

    protected override bool Accepts(CollectibleObject part) => part is ItemClockDrive;

    protected override float[][] genTransformationMatrices() => [OnAxle];
}
