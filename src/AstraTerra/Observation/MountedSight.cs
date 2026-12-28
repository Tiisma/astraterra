using System.Buffers.Binary;

namespace AstraTerra.Observation;

/// <summary>A horizontal sight, in Vintage Story camera radians.</summary>
/// <param name="Driven">Whether a <see cref="ClockDrive"/> follows the sky. Without it the stars drift through.</param>
public readonly record struct MountedSight(float Yaw, float Pitch, int Zoom, bool Driven = false)
{
    private const byte DrivenFlag = 0x80;


    /// <summary>
    /// The first twenty steps reach a hundredth of the naked-eye field. Later steps carry the same
    /// ratio on, so a mount saved before they existed still opens on the view it was left with.
    /// </summary>
    public const int Steps = 27;

    /// <summary>
    /// The field at the last step, about 1/407 of the naked eye's. Jupiter, drawn a tenth of a degree
    /// wide, nearly fills the eyepiece here, so there is nothing left to resolve beyond it.
    /// </summary>
    public const float NarrowestField = 0.00246f;

    private const float WidestField = 0.45f;
    private const float ReferenceField = 0.01f;
    private const int ReferenceStep = 20;

    public static MountedSight Initial(float yaw) => new(Normalize(yaw), MathF.PI * 5 / 6, 1);

    public bool IsValid => Yaw is >= 0 and < MathF.Tau
        && Pitch is >= SkyLyingPolicy.LookUpPitch and <= MathF.PI
        && Zoom is >= 1 and <= Steps;

    // Constant fractional steps keep fine adjustments useful even at the narrowest field.
    public static float FieldAt(int zoom) => WidestField * MathF.Pow(ReferenceField / WidestField, (zoom - 1f) / (ReferenceStep - 1));

    public MountedSight Aim(float mouseYaw, float mousePitch, bool dragging, TelescopeOptics optics)
    {
        if (!dragging || !float.IsFinite(mouseYaw) || !float.IsFinite(mousePitch)) return this;

        var field = optics.FieldAt(Zoom);
        var delta = MathF.IEEERemainder(mouseYaw - Yaw, MathF.Tau);
        return PointedAt(Yaw + delta * field, Pitch + (mousePitch - Pitch) * field);
    }

    /// <summary>This sight turned to a new direction, kept between the horizon and overhead.</summary>
    public MountedSight PointedAt(float yaw, float pitch) => this with
    {
        Yaw = Normalize(yaw),
        Pitch = Math.Clamp(pitch, SkyLyingPolicy.LookUpPitch, MathF.PI)
    };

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
        data[8] = (byte)(Driven ? Zoom | DrivenFlag : Zoom);
        return data;
    }

    public static MountedSight? Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length != 9) return null;
        var sight = new MountedSight(BinaryPrimitives.ReadSingleLittleEndian(data),
            BinaryPrimitives.ReadSingleLittleEndian(data[4..]), data[8] & ~DrivenFlag, (data[8] & DrivenFlag) != 0);
        return sight.IsValid ? sight : null;
    }
}
