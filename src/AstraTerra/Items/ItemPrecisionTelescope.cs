using AstraTerra.Observation;

namespace AstraTerra.Items;

public sealed class ItemPrecisionTelescope : ItemTelescope
{
    public override TelescopeOptics Optics => TelescopeOptics.Precision;
}
