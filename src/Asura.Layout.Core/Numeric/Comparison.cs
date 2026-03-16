using System;
using System.Runtime.CompilerServices;

namespace Asura.Layout.Core.Numeric;

internal static class Comparison
{
    private const float Epsilon = 0.0001f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsUndefined(float value) => float.IsNaN(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsDefined(float value) => !float.IsNaN(value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool InexactEquals(float a, float b)
    {
        if (IsDefined(a) && IsDefined(b))
            return MathF.Abs(a - b) < Epsilon;
        return IsUndefined(a) && IsUndefined(b);
    }

    public static float MaxOrDefined(float a, float b)
    {
        if (IsDefined(a) && IsDefined(b)) return MathF.Max(a, b);
        return IsDefined(a) ? a : b;
    }

    public static float MinOrDefined(float a, float b)
    {
        if (IsDefined(a) && IsDefined(b)) return MathF.Min(a, b);
        return IsDefined(a) ? a : b;
    }
}
