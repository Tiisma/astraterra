namespace AstraTerra.Items;

/// <summary>
/// A plate out of its instrument. Clicked onto an astrolabe in an inventory it changes places with the
/// one seated there; see <see cref="ItemAstrolabe.TryMergeStacks"/>.
/// </summary>
public sealed class ItemAstrolabePlate : ItemPlateHolder;
