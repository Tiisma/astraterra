using AstraTerra.Observation;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace AstraTerra.Blocks;

public sealed class BlockEntityDeepSkyTelescope : BlockEntity
{
    private const int SetSight = 1001;
    public MountedSight? Sight { get; private set; }

    public void SaveSight(ICoreClientAPI client, MountedSight sight)
    {
        if (sight.IsValid && sight != Sight)
        {
            client.Network.SendBlockEntityPacket(Pos, SetSight, sight.Encode());
        }
    }

    public override void OnReceivedClientPacket(
        IServerPlayer fromPlayer, int packetId, SerializedData data, ref CachedAccessPerms perms)
    {
        if (packetId != SetSight)
        {
            base.OnReceivedClientPacket(fromPlayer, packetId, data, ref perms);
            return;
        }

        if (MountedSight.Decode(data.RawData) is { } sight
            && perms.TryAccessingBlockAtPos(EnumBlockAccessFlags.Use, true, "deep-sky telescope"))
        {
            Sight = sight;
            MarkDirty();
        }
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        if (Sight is { } sight) tree.SetBytes("sight", sight.Encode());
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor world)
    {
        base.FromTreeAttributes(tree, world);
        Sight = MountedSight.Decode(tree.GetBytes("sight"));
    }
}
