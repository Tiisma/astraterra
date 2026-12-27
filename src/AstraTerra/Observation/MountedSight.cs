using System.Buffers.Binary;

namespace AstraTerra.Observation;

/// <summary>A fixed horizontal sight, in Vintage Story camera radians. The stars drift through it.</summary>
public readonly record struct MountedSight(float Yaw, float Pitch, int Zoom)
{
    public const int Steps = 20;
    public const float NarrowestField = 0.01f;

    public static MountedSight Initial(float yaw) => new(Normalize(yaw), MathF.PI * 5 / 6, 1);

    public bool IsValid => Yaw is >= 0 and < MathF.Tau
        && Pitch is >= SkyLyingPolicy.LookUpPitch and <= MathF.PI
        && Zoom is >= 1 and <= Steps;

    // Constant fractional steps keep fine adjustments useful even at the narrowest field.
    public static float FieldAt(int zoom) => 0.45f * MathF.Pow(NarrowestField / 0.45f, (zoom - 1f) / (Steps - 1));

    public MountedSight Aim(float mouseYaw, float mousePitch, bool dragging)
    {
        if (!dragging || !float.IsFinite(mouseYaw) || !float.IsFinite(mousePitch)) return this;

        var field = FieldAt(Zoom);
        var delta = MathF.IEEERemainder(mouseYaw - Yaw, MathF.Tau);
        return this with
        {
            Yaw = Normalize(Yaw + delta * field),
            Pitch = Math.Clamp(Pitch + (mousePitch - Pitch) * field, SkyLyingPolicy.LookUpPitch, MathF.PI)
        };
    }

    private static float Normalize(float yaw)
    {
        var angle = yaw % MathF.Tau;
        return angle < 0 ? (angle + MathF.Tau) % MathF.Tau : angle;
    }

    public byte[] Encode()
    {
        var data = new byte[9];
        BinaryPrimitives.WriteSingleLittleEndian(data, Yaw);
        BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(4), Pitch);
        data[8] = (byte)Zoom;
        return data;
    }

    public static MountedSight? Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length != 9) return null;
        var sight = new MountedSight(BinaryPrimitives.ReadSingleLittleEndian(data),
            BinaryPrimitives.ReadSingleLittleEndian(data[4..]), data[8]);
        return sight.IsValid ? sight : null;
    }
}
