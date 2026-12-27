using AstraTerra.Astronomy;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vector3 = System.Numerics.Vector3;

namespace AstraTerra.Client.Rendering;

public static partial class NearBodyMeshBuilder
{
    // A polar grid keeps the full radial resolution even when the projected ellipse is a line.
    public static MeshData BuildRing(PlacedNearBody placed, float radius,
        IReadOnlyList<NearBodyShadows> casters)
    {
        const int sectors = 256, bands = 32;
        var body = new NearBodyShadows(placed);
        var ring = body.Ring ?? throw new ArgumentException("Missing ring", nameof(placed));
        var mesh = new MeshData((sectors + 1) * (bands + 1), sectors * bands * 6,
            withNormals: false, withUv: true, withRgba: true, withFlags: true) { mode = EnumDrawMode.Triangles };
        var sun = NearBodyShadows.Vector(placed.SunDirection);
        var incidence = Vector3.Dot(body.Normal, sun);
        var brightness = placed.Body.Brightness * (.3 + .7 * Math.Sqrt(Math.Abs(incidence)));
        // The normal faces the observer. On the unlit side, sunlight has to
        // travel through the debris before it can scatter toward the eye.
        if (incidence < 0) brightness *= 1 - .7 * Math.Clamp(ring.Opacity, 0, 1);
        var profile = ring.RadialRgba;
        for (var i = 0; i <= sectors; i++)
        {
            var angle = i * (2 * Math.PI / sectors);
            var x = Math.Cos(angle);
            var y = Math.Sin(angle);
            var spoke = body.Major * (float)x + body.Minor * (float)y;
            for (var j = 0; j <= bands; j++)
            {
                var t = (double)j / bands;
                var r = ring.Inner + t * (ring.Outer - ring.Inner);
                var uv = ring.InnerUv + t * (ring.OuterUv - ring.InnerUv);
                var offset = spoke * (float)r;
                var point = body.Center + offset * body.Radius;
                // Project from the moon. Flattening the ring onto the planet's
                // billboard loses the much larger apparent width of the near arc.
                var depth = point.Length();
                var eyeRay = point / depth;
                var vertex = radius * eyeRay;
                var visible = 1f;
                if (y < 0)
                {
                    // Intersect this ray with the same disc used to draw the globe.
                    var projected = offset - Vector3.Dot(offset, body.Toward) * body.Toward;
                    var scale = (float)placed.SeparationRatio / -Vector3.Dot(point, body.Toward);
                    visible = Math.Clamp((projected.Length() * scale - 1) * 60, 0, 1);
                }
                var opacity = visible * placed.HorizonFade * ring.BandOpacity(r);
                for (var k = 0; k < casters.Count && opacity > 0; k++)
                {
                    var moon = casters[k];
                    if (ReferenceEquals(moon.Body, body.Body)) continue;
                    var along = Vector3.Dot(moon.Center, eyeRay);
                    if (along <= 0 || along >= depth || moon.Radius <= 0) continue;
                    var miss = (moon.Center - along * eyeRay).Length();
                    opacity *= Math.Clamp((miss / moon.Radius - .95f) / .05f, 0, 1);
                }
                var lit = body.Sunlight(point, sun, casters, onRing: true);
                var shade = (int)(255 * Math.Clamp(NightSideLight + brightness * lit, 0, 1));
                // Sample texel centres at the edges to avoid wrapping across the gap.
                var u = profile is null ? .5 + x * uv : (.5 + t * (profile.Length - 1)) / profile.Length;
                var v = profile is null ? .5 + y * uv * ring.BakedOpenness : .5;
                mesh.AddVertexWithFlags(vertex.X, vertex.Y, vertex.Z, (float)u, (float)v,
                    ColorUtil.ColorFromRgba(shade, shade, shade, (int)(255 * opacity)), 0);
                if (i == 0 || j == 0) continue;
                var corner = mesh.VerticesCount - bands - 3;
                mesh.AddIndex(corner);
                mesh.AddIndex(corner + 1);
                mesh.AddIndex(corner + bands + 2);
                mesh.AddIndex(corner);
                mesh.AddIndex(corner + bands + 2);
                mesh.AddIndex(corner + bands + 1);
            }
        }
        return mesh;
    }
}
