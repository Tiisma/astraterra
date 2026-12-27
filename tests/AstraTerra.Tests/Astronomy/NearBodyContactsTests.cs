using System.Numerics;
using AstraTerra.Astronomy;
using Xunit;

namespace AstraTerra.Tests.Astronomy;

public sealed class NearBodyContactsTests
{
    private static readonly NearBodyFace Disc = new(1, [-1], 1);

    private static NearBodyShadows Body(Vector3 position, float radius, NearBodyFace? face = null)
    {
        var d = position.Length();
        var dir = position / d;
        var diameter = Math.Atan(radius / d) * 360 / Math.PI;
        var body = new NearBodyEntry("test", "Moon", NearBodyKind.Moon, diameter, 0, 0, 0, 1, face ?? Disc);
        return new NearBodyShadows(new PlacedNearBody(body, new SkyDirection(dir.X, dir.Y, dir.Z),
            new SkyDirection(1, 0, 0), 60, diameter, .5, d));
    }

    [Fact]
    public void Spin_uses_calendar_time_including_retrograde_rewind_and_whole_turns()
    {
        var surface = Disc.WithSurfaceMap(2, 2, new int[4], -1.25, .125).SurfaceMap!;
        Assert.Equal(.875, surface.PhaseAt(1));
        Assert.Equal(.375, surface.PhaseAt(-1));
        Assert.Equal(surface.PhaseAt(1), surface.PhaseAt(4000001));
        Assert.Null(Disc.WithSurfaceMap(2, 2, [], 1, 0).SurfaceMap);
        Assert.Null(Disc.WithSurfaceMap(2, 2, new int[4], double.NaN, 0).SurfaceMap);
    }

    [Fact]
    public void Filter_keeps_off_axis_shadows_and_daytime_foregrounds_but_skips_distant_misses()
    {
        var giant = Body(Vector3.UnitZ, .2f);
        var caster = Body(new(.8f, 0, 1), .02f);
        var transit = Body(new(0, 0, .6f), .02f);
        var miss = Body(new(-.8f, 0, 1), .02f);
        NearBodyShadows[] system = [giant, caster, transit, miss];
        var output = new float[16];
        Assert.Equal(1, NearBodyContacts.Collect(giant, Vector3.UnitX, system, false, false, output));
        Assert.Equal(.8f, output[0], 5);
        Assert.Equal(2, NearBodyContacts.Collect(giant, Vector3.UnitX, system, false, true, output));
        Assert.Equal(.6f, output[6], 5);
    }

    [Fact]
    public void Ring_pass_keeps_the_parent_and_a_moon_outside_the_globe()
    {
        var giant = Body(Vector3.UnitZ, .2f, Disc.WithRing(Disc,.3,.49,.2,1.4,3.7,0,.8,.031,0));
        var moon = Body(new(.33f, 0, .6f), .01f);
        var data = new float[8];
        Assert.Equal(2, NearBodyContacts.Collect(giant, Vector3.UnitY, [giant, moon], true, false, data));
        Assert.Equal(0, NearBodyContacts.Collect(giant, Vector3.UnitY, [giant, moon], false, true, data));
    }

    [Fact]
    public void Candidate_selection_preserves_a_grazing_penumbra_and_allocates_no_per_frame_arrays()
    {
        var planet = Body(Vector3.UnitZ,.2f);
        var grazer = Body(new(.9f,.212f,1),.01f);
        NearBodyShadows[] system = [planet, grazer];
        var data = new float[8];
        Assert.Equal(1, NearBodyContacts.Collect(planet, Vector3.UnitX, system, false, false, data));
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; ++i)
            NearBodyContacts.Collect(planet, Vector3.UnitX, system, false, false, data);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
    }
}
