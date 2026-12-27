using System.Numerics;

namespace AstraTerra.Astronomy;

/// <summary>
/// Local geometry for a planet and its satellites. One unit is the observer's orbital radius.
/// Occlusion uses the eye ray. Illumination instead tests a parallel ray toward the sun, so
/// a moon can eclipse a planet without being in front of it on screen, and vice versa.
/// </summary>
public readonly struct NearBodyShadows
{
    private static readonly double SolarSlope = Math.Tan(NearBodyLight.SunAngularDiameterDeg * Math.PI / 360);

    public readonly Vector3 Center;
    public readonly float Radius;
    public readonly Vector3 Right;
    public readonly Vector3 Up;
    public readonly Vector3 Toward;
    public readonly NearBodyRing? Ring;
    public readonly Vector3 Major;
    public readonly Vector3 Minor;
    public readonly Vector3 Normal;
    public readonly NearBodyEntry Body;
    public readonly float Roll;

    public NearBodyShadows(PlacedNearBody body)
    {
        Body = body.Body;
        Toward = -Vector(body.Direction);
        Center = -Toward * (float)body.SeparationRatio;
        Radius = (float)(body.SeparationRatio * Math.Tan(body.GlobeAngularDiameterDeg * Math.PI / 360));
        var reference = Math.Abs(Toward.Y) > .999 ? -Vector3.UnitZ : Vector3.UnitY;
        Right = Vector3.Normalize(Vector3.Cross(reference, -Toward));
        Up = Vector3.Cross(-Toward, Right);
        Ring = Body.Face.Ring;
        Roll = body.EquatorialPole is { } pole
            ? MathF.Atan2(Vector3.Dot(Vector(pole), Right), Vector3.Dot(Vector(pole), Up))
            : (float)(Ring?.Roll ?? 0);
        var opening = (float)Math.Clamp(Ring?.Openness ?? 0, .02, 1);
        var depth = MathF.Sqrt(1 - opening * opening);
        Major = MathF.Cos(Roll) * Right - MathF.Sin(Roll) * Up;
        var vertical = MathF.Sin(Roll) * Right + MathF.Cos(Roll) * Up;
        Minor = depth * Toward - opening * vertical;
        Normal = depth * vertical + opening * Toward;
    }

    public static Vector3 Vector(SkyDirection d) => new((float)d.X, (float)d.Y, (float)d.Z);

    public Vector3 Surface(float x, float y)
        => Center + Radius * (x * Right + y * Up + MathF.Sqrt(Math.Max(0, 1 - x*x - y*y)) * Toward);

    // The globe is a tangent-plane disc. The ring occupies an actual plane in
    // space, so the eye and the ground eclipse sampler must use the same ray.
    public double SkyTransmission(Vector3 ray)
    {
        var cosine = Vector3.Dot(-Toward, ray);
        if (cosine <= 0 || Radius <= 0) return 1;
        var offset = (ray / cosine + Toward) * (Center.Length() / Radius);
        if (offset.LengthSquared() <= 1) return 0;
        return RingTransmission(Vector3.Zero, ray);
    }

    public double RingTransmission(Vector3 point, Vector3 ray, bool finiteSun = false)
    {
        if (Ring is null || Radius <= 0) return 1;
        var cosine = Vector3.Dot(Normal, ray);
        if (Math.Abs(cosine) < 1e-6f) return 1;
        var distance = Vector3.Dot(Normal, Center - point) / cosine;
        if (distance <= 0) return 1;
        // Project the solar diameter onto the ring plane. At grazing incidence the
        // penumbra spreads over a wider swath and a narrow gap becomes less distinct.
        var blur = finiteSun ? distance * .004625f / (Radius * Math.Abs(cosine)) : 0;
        return Ring.TransmissionAt((point + distance * ray - Center).Length() / Radius, blur);
    }

    public double GlobeTransmission(Vector3 point, Vector3 sun)
    {
        var offset = Center - point;
        var distance = Vector3.Dot(offset, sun);
        if (distance <= 0 || Radius <= 0) return 1;
        // Project the solar disc onto the caster plane. Keep squared distances
        // in double precision and skip all trig outside the partial contacts.
        var delta = offset - distance * sun;
        var missSquared = (double)delta.X * delta.X + (double)delta.Y * delta.Y + (double)delta.Z * delta.Z;
        var solarRadius = distance * SolarSlope;
        var outer = Radius + solarRadius;
        if (missSquared >= outer * outer) return 1;
        var inner = Radius - solarRadius;
        var ratio = Radius / solarRadius;
        if (missSquared <= inner * inner) return inner >= 0 ? 0 : 1 - ratio * ratio;

        // The common chord cuts a circular segment from each disc. Sum their
        // areas in solar-radius units, including the smaller segment of an
        // annular eclipse as the moon enters or leaves the solar limb.
        var miss = Math.Sqrt(missSquared);
        var sunCut = ((miss - Radius) * (miss + Radius) + solarRadius * solarRadius) / (2 * miss * solarRadius);
        var moonCut = ((miss - solarRadius) * (miss + solarRadius) + (double)Radius * Radius) / (2 * miss * Radius);
        var coverage = (Segment(sunCut) + ratio * ratio * Segment(moonCut)) / Math.PI;
        return Math.Clamp(1 - coverage, 0, 1);

        static double Segment(double cut)
        {
            var x = Math.Clamp(cut, -1, 1);
            return Math.Acos(x) - x * Math.Sqrt(1 - x * x);
        }
    }

    public double Sunlight(Vector3 point, Vector3 sun, IReadOnlyList<NearBodyShadows> casters, bool onRing)
    {
        var light = onRing ? GlobeTransmission(point, sun) : RingTransmission(point, sun, finiteSun: true);
        for (var i = 0; i < casters.Count && light > 0; i++)
        {
            var other = casters[i];
            if (ReferenceEquals(other.Body, Body)) continue;
            light *= other.GlobeTransmission(point, sun) * other.RingTransmission(point, sun, finiteSun: true);
        }
        return light;
    }
}
