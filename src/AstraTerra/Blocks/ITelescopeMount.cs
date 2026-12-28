using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace AstraTerra.Blocks;

/// <summary>A block a player can observe through, which remembers where it was left pointing.</summary>
public interface ITelescopeMount
{
    BlockPos MountPos { get; }

    MountedSight? Sight { get; }

    /// <summary>The telescope standing here, or nothing if the mount is empty.</summary>
    TelescopeOptics? Optics { get; }

    /// <summary>Whether a clock is fitted that can turn this mount with the sky.</summary>
    bool HasClockDrive { get; }
}

/// <summary>Carries a mount's sight from the observer who aimed it to the server that keeps it.</summary>
internal static class MountedSightSync
{
    public const int PacketId = 1001;
    private const string Attribute = "sight";

    public static void Send(ICoreClientAPI client, ITelescopeMount mount, MountedSight sight)
    {
        if (sight.IsValid && sight != mount.Sight)
        {
            client.Network.SendBlockEntityPacket(mount.MountPos, PacketId, sight.Encode());
        }
    }

    /// <summary>The sight a player sent, or null if it is malformed or the block is not theirs to use.</summary>
    public static MountedSight? Receive(SerializedData data, ref BlockEntity.CachedAccessPerms perms, string blockName)
        => MountedSight.Decode(data.RawData) is { } sight
            && perms.TryAccessingBlockAtPos(EnumBlockAccessFlags.Use, true, blockName)
                ? sight
                : null;

    public static void Write(ITreeAttribute tree, MountedSight? sight)
    {
        if (sight is { } value) tree.SetBytes(Attribute, value.Encode());
    }

    public static MountedSight? Read(ITreeAttribute tree) => MountedSight.Decode(tree.GetBytes(Attribute));
}
