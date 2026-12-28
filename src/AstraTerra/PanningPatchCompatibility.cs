using System.Text;
using Vintagestory.API.Common;

namespace AstraTerra;

public sealed class PanningPatchCompatibility : ModSystem
{
    private const string LegacyPan = "game:blocktypes/wood/pan";
    private const string WoodTypedPan = "game:blocktypes/wood/woodtyped/pan";

    // Select the available pan before the game's JSON patch loader runs at 0.05.
    public override double ExecuteOrder() => 0.04;

    public override void AssetsLoaded(ICoreAPI api)
    {
        if (api.Assets.TryGet(new AssetLocation(WoodTypedPan + ".json"), false) is not null
            || api.Assets.TryGet(new AssetLocation(LegacyPan + ".json"), false) is null)
        {
            return;
        }

        var patch = api.Assets.Get(new AssetLocation("astraterra:patches/pan-sky-disc-drop.json"));
        patch.Data = Encoding.UTF8.GetBytes(
            patch.ToText().Replace(WoodTypedPan, LegacyPan, StringComparison.Ordinal));
    }
}
