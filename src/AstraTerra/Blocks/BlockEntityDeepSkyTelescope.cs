using AstraTerra.Observation;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace AstraTerra.Blocks;

public sealed class BlockEntityDeepSkyTelescope : BlockEntity, ITelescopeMount
{
    public BlockPos MountPos => Pos;

    public MountedSight? Sight { get; private set; }

    public TelescopeOptics? Optics => TelescopeOptics.DeepSky;

    public override void OnReceivedClientPacket(
        IServerPlayer fromPlayer, int packetId, SerializedData data, ref CachedAccessPerms perms)
    {
        if (packetId != MountedSightSync.PacketId)
        {
            base.OnReceivedClientPacket(fromPlayer, packetId, data, ref perms);
            return;
        }

        if (MountedSightSync.Receive(data, ref perms, "deep-sky telescope") is { } sight)
        {
            Sight = sight;
            MarkDirty();
        }
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        MountedSightSync.Write(tree, Sight);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor world)
    {
        base.FromTreeAttributes(tree, world);
        Sight = MountedSightSync.Read(tree);
    }
}
