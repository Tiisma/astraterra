using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class MountedSightTests
{
    [Fact]
    public void Holds_A_Horizontal_Direction_Until_Deliberately_Dragged()
    {
        var sight = MountedSight.Initial(1);
        Assert.Equal(sight, sight.Aim(2, 2, false, TelescopeOptics.DeepSky));
        var moved = sight.Aim(2, 2, true, TelescopeOptics.DeepSky);
        Assert.True(moved.Yaw > sight.Yaw);
        Assert.True(moved.Pitch < sight.Pitch);
        Assert.Equal(moved, moved.Aim(1, 3, false, TelescopeOptics.DeepSky));
    }

    [Fact]
    public void Drag_Crosses_North_By_The_Short_Arc_And_Stays_Above_The_Horizon()
    {
        var sight = MountedSight.Initial(-.01f);
        var moved = sight.Aim(.03f, 5, true, TelescopeOptics.DeepSky);
        Assert.InRange(moved.Yaw, .0079f, .0081f);
        Assert.Equal(MathF.PI, moved.Pitch);
        Assert.Equal(SkyLyingPolicy.LookUpPitch, moved.Aim(0, -1, true, TelescopeOptics.DeepSky).Pitch);
    }

    [Fact]
    public void Every_Step_Tightens_The_Field_And_Slows_Panning_Proportionally()
    {
        var last = 1f;
        for (var step = 1; step <= MountedSight.Steps; step++)
        {
            var sight = MountedSight.Initial(0) with { Zoom = step };
            var field = MountedSight.FieldAt(step);
            Assert.True(field > 0 && field < last);
            Assert.Equal(field, sight.Aim(1, 2, true, TelescopeOptics.DeepSky).Yaw, 6);
            last = field;
        }
    }

    /// <summary>Mounts save a step, not a field, so the steps they already use may not move.</summary>
    [Fact]
    public void Extending_The_Zoom_Leaves_The_First_Twenty_Steps_Where_They_Were()
    {
        for (var step = 1; step <= 20; step++)
        {
            Assert.Equal(0.45f * MathF.Pow(0.01f / 0.45f, (step - 1f) / 19f), MountedSight.FieldAt(step), 6);
        }

        Assert.Equal(MountedSight.NarrowestField, MountedSight.FieldAt(MountedSight.Steps), 5);
    }

    [Fact]
    public void Save_And_Packet_Round_Trip_Exactly_And_Reject_Invalid_Mounts()
    {
        var sight = MountedSight.Initial(-2) with { Zoom = 19 };
        Assert.Equal(sight, MountedSight.Decode(sight.Encode()));
        Assert.Equal(sight with { Driven = true }, MountedSight.Decode((sight with { Driven = true }).Encode()));
        Assert.Null(MountedSight.Decode([]));
        Assert.Null(MountedSight.Decode(new byte[10]));
        Assert.Null(MountedSight.Decode((sight with { Yaw = float.NaN }).Encode()));
        Assert.Null(MountedSight.Decode((sight with { Pitch = float.PositiveInfinity }).Encode()));
        Assert.Null(MountedSight.Decode((sight with { Pitch = 4 }).Encode()));
        Assert.Null(MountedSight.Decode((sight with { Zoom = 0 }).Encode()));
        Assert.Null(MountedSight.Decode((sight with { Zoom = 28 }).Encode()));
    }
}
