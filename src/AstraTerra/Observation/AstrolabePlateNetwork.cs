using AstraTerra.Items;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace AstraTerra.Observation;

[ProtoContract]
public sealed class AstrolabePlateLatitudePacket
{
    [ProtoMember(1)]
    public int LatitudeDeg;
}

/// <summary>
/// Tells the server which latitude a player has begun to cut.
/// </summary>
/// <remarks>
/// Holding the button and sneaking reach the server on their own; the mouse wheel does not. This is
/// the only thing it has to be told, and it starts the server's clock rather than stopping it.
/// </remarks>
public static class AstrolabePlateNetwork
{
    public const string ChannelName = "astraterraplatelatitude";

    public static void RegisterServer(ICoreServerAPI api)
        => api.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<AstrolabePlateLatitudePacket>()
            .SetMessageHandler<AstrolabePlateLatitudePacket>(OnLatitude);

    public static void RegisterClient(ICoreClientAPI api)
        => api.Network.RegisterChannel(ChannelName).RegisterMessageType<AstrolabePlateLatitudePacket>();

    public static void Send(ICoreAPI? api, int latitudeDeg)
        => (api as ICoreClientAPI)?.Network.GetChannel(ChannelName)
            ?.SendPacket(new AstrolabePlateLatitudePacket { LatitudeDeg = latitudeDeg });

    private static void OnLatitude(IServerPlayer player, AstrolabePlateLatitudePacket packet)
    {
        if (player.InventoryManager?.ActiveHotbarSlot?.Itemstack is { Collectible: ItemAstrolabePlate } plate
            && player.Entity?.Attributes is { } attributes)
        {
            AstrolabePlateCutting.Request(attributes, plate, packet.LatitudeDeg);
        }
    }
}
