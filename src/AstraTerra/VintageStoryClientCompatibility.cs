using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace AstraTerra;

internal static class VintageStoryClientCompatibility
{
    // 1.23 exposes the vertical wheel delta as a property. 1.22 uses the delta field.
    private static readonly System.Func<MouseWheelEventArgs, int>? ReadVerticalDelta =
        typeof(MouseWheelEventArgs).GetProperty("DeltaYInt")?.GetMethod
            ?.CreateDelegate<System.Func<MouseWheelEventArgs, int>>();

    private static readonly System.Reflection.FieldInfo? LegacyWheelDelta =
        typeof(MouseWheelEventArgs).GetField("delta");

    private static readonly System.Reflection.FieldInfo? SuppressAnimation =
        typeof(AnimationMetaData).GetField("SuppressDefaultAnimation")
        ?? typeof(AnimationMetaData).GetField("SupressDefaultAnimation");

    public static int MouseWheelDelta(MouseWheelEventArgs args) =>
        ReadVerticalDelta?.Invoke(args) ?? (int)(LegacyWheelDelta!.GetValue(args)!);

    public static void SuppressDefaultAnimation(AnimationMetaData animation) =>
        SuppressAnimation!.SetValue(animation, true);
}
