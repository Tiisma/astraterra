using System.Numerics;

namespace AstraTerra.Astronomy;

/// <summary>Conservative bounds for the receiver's sun rays and eye rays.</summary>
public static class NearBodyContacts
{
    public const int MaximumBodies = 16;

    public static int Collect(in NearBodyShadows receiver, Vector3 sun, IReadOnlyList<NearBodyShadows> system,
        bool onRing, bool daylight, Span<float> output)
    {
        var reach = receiver.Radius * (onRing ? (float)(receiver.Ring?.Outer ?? 1) : 1f);
        int count = 0;
        for (var i = 0; i < system.Count; i++)
        {
            var other = system[i];
            if (ReferenceEquals(receiver.Body, other.Body) && !onRing) continue;
            var delta = other.Center - receiver.Center;
            var forward = Vector3.Dot(delta, sun);
            // Allow for the whole solar disc, even on the far side of the receiver.
            var bound = reach + other.Radius + .00463f * (Math.Max(0, forward) + reach);
            var shadow = forward >= -reach && (delta - forward * sun).LengthSquared() <= bound * bound;
            if (!shadow)
            {
                if (!daylight && !onRing) continue;
                // Occlusion uses the eye, independently of the direction of sunlight.
                var along = Vector3.Dot(other.Center, -receiver.Toward);
                if (along <= 0 || along > receiver.Center.Length() + reach + other.Radius) continue;
                var eyeBound = reach + other.Radius;
                if ((other.Center + along * receiver.Toward).LengthSquared() > eyeBound * eyeBound) continue;
            }
            var index = 4 * count++;
            output[index] = other.Center.X;
            output[index+1] = other.Center.Y;
            output[index+2] = other.Center.Z;
            output[index+3] = other.Radius;
        }
        return count;
    }
}
