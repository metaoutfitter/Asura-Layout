using System;

namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

internal static class BoundAxisUtils
{
    public static FloatOptional BoundAxisWithinMinAndMax(
        Node node, FlexDirection axis, FloatOptional value, float axisSize)
    {
        var min = node.Style.GetMinDimension(FlexDirectionUtils.Dimension(axis)).Resolve(axisSize);
        var max = node.Style.GetMaxDimension(FlexDirectionUtils.Dimension(axis)).Resolve(axisSize);

        var result = value;
        if (max.IsDefined && max.Unwrap() >= 0 && result.IsDefined)
            result = new FloatOptional(MathF.Min(result.Unwrap(), max.Unwrap()));
        if (min.IsDefined && min.Unwrap() >= 0 && result.IsDefined)
            result = new FloatOptional(MathF.Max(result.Unwrap(), min.Unwrap()));

        return result;
    }

    public static float BoundAxis(
        Node node, FlexDirection axis, float value, float axisSize, float widthSize)
    {
        var bounded = BoundAxisWithinMinAndMax(node, axis, new FloatOptional(value), axisSize);
        return MathF.Max(bounded.UnwrapOr(0f),
            node.GetLeadingPaddingAndBorder(axis, widthSize) +
            node.GetTrailingPaddingAndBorder(axis, widthSize));
    }
}
