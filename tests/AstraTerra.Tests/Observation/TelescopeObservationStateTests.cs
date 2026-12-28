using AstraTerra.Client.Observation;
using AstraTerra.Client.Rendering;
using AstraTerra.Observation;
using Xunit;

namespace AstraTerra.Tests.Observation;

public sealed class TelescopeObservationStateTests
{
    [Theory]
    [InlineData(ObservationMode.Observe, ObservationMode.Draw)]
    [InlineData(ObservationMode.Draw, ObservationMode.Inspect)]
    [InlineData(ObservationMode.Inspect, ObservationMode.RemoveSegment)]
    [InlineData(ObservationMode.RemoveSegment, ObservationMode.Observe)]
    public void Mode_Cycle_Follows_Agreed_Order(ObservationMode current, ObservationMode expectedNext)
    {
        Assert.Equal(expectedNext, TelescopeObservationState.NextMode(current));
    }

    [Fact]
    public void Tripod_Has_Its_Own_Observation_Only_Zoom_And_Restores_Handheld_Settings()
    {
        TelescopeScopeState.Begin();
        TelescopeScopeState.ScrollZoom(99);
        var mode = TelescopeScopeState.Mode;
        TelescopeScopeState.CycleMode();
        var editing = TelescopeScopeState.Mode;
        TelescopeScopeState.End();

        try
        {
            TelescopeScopeState.BeginMounted(14, TelescopeOptics.DeepSky);
            Assert.True(TelescopeScopeState.IsMounted);
            Assert.Equal(14, TelescopeScopeState.ZoomStep);
            TelescopeScopeState.CycleMode();
            Assert.Equal(ObservationMode.Observe, TelescopeScopeState.Mode);
            TelescopeScopeState.ScrollZoom(99);
            Assert.Equal(27, TelescopeScopeState.ZoomStep);
            Assert.Equal(MountedSight.NarrowestField, TelescopeScopeState.GetFovMultiplier(), 5);
            TelescopeScopeState.ScrollZoom(-99);
            Assert.Equal(0.45f, TelescopeScopeState.GetFovMultiplier(), 6);
            TelescopeScopeState.End();
            Assert.False(TelescopeScopeState.IsScoped);
            Assert.False(TelescopeScopeState.IsMounted);
            Assert.Equal(editing, TelescopeScopeState.Mode);
            Assert.Equal(5, TelescopeScopeState.ZoomStep);
            Assert.Equal(5, TelescopeScopeState.MaxZoomStep);
        }
        finally
        {
            TelescopeScopeState.End();
            while (TelescopeScopeState.Mode != mode) TelescopeScopeState.CycleMode();
        }
    }

    [Fact]
    public void A_Handheld_Telescope_On_A_Tripod_Keeps_Its_Own_Zoom_Range()
    {
        TelescopeScopeState.BeginMounted(27, TelescopeOptics.Brass);
        try
        {
            // A sight left by a stronger telescope opens at the most this one can do.
            Assert.Equal(5, TelescopeScopeState.ZoomStep);
            Assert.Equal(0.12f, TelescopeScopeState.GetFovMultiplier(), 4);
        }
        finally
        {
            TelescopeScopeState.End();
        }
    }

    [Theory]
    [InlineData(1, "2×")]
    [InlineData(27, "407×")]
    public void The_Eyepiece_Title_Reads_Out_Magnification(int step, string expected)
        => Assert.Contains(expected, TelescopeScopeRenderer.TitleText(TelescopeOptics.DeepSky, step, true, ObservationMode.Observe));

    [Fact]
    public void The_Title_Offers_The_Clock_Drive_Only_Where_A_Clock_Is_Fitted()
    {
        static string Title(bool? clock)
            => TelescopeScopeRenderer.TitleText(TelescopeOptics.DeepSky, 1, true, ObservationMode.Observe, clock);

        Assert.Contains("clock drive off", Title(false));
        Assert.Contains("clock drive on", Title(true));
        Assert.DoesNotContain("clock drive", Title(null));
        Assert.False(MountedSight.Initial(0).Driven);
    }

    [Fact]
    public void ScopeZoom_Defaults_To_Five_Steps()
    {
        TelescopeScopeState.Begin();

        TelescopeScopeState.ScrollZoom(99);

        Assert.Equal(TelescopeObservationState.MaxZoomStep, TelescopeScopeState.MaxZoomStep);
        Assert.Equal(5, TelescopeScopeState.ZoomStep);
        Assert.Equal(0.12f, TelescopeScopeState.GetFovMultiplier(), precision: 4);
        TelescopeScopeState.End();
    }

    [Fact]
    public void ScopeZoom_Can_Use_Ten_Step_Higher_Zoom_Telescope()
    {
        TelescopeScopeState.Begin(TelescopeOptics.Precision);

        TelescopeScopeState.ScrollZoom(99);

        Assert.Equal(10, TelescopeScopeState.MaxZoomStep);
        Assert.Equal(10, TelescopeScopeState.ZoomStep);
        Assert.Equal(0.06f, TelescopeScopeState.GetFovMultiplier(), precision: 4);
        TelescopeScopeState.End();
    }

    [Fact]
    public void ScopeZoom_Clamps_Back_When_Returning_To_Five_Step_Telescope()
    {
        TelescopeScopeState.Begin(TelescopeOptics.Precision);
        TelescopeScopeState.ScrollZoom(99);

        TelescopeScopeState.Begin();

        Assert.Equal(TelescopeObservationState.MaxZoomStep, TelescopeScopeState.MaxZoomStep);
        Assert.Equal(5, TelescopeScopeState.ZoomStep);
        TelescopeScopeState.End();
    }
}
