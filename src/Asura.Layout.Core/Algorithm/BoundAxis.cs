using System;

namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

internal static class BoundAxisUtils
{
    public static float PaddingAndBorderForAxis(
        Node node, FlexDirection axis, Direction direction, float widthSize)
    {
        return node.Style.ComputeInlineStartPaddingAndBorder(axis, direction, widthSize) +
               node.Style.ComputeInlineEndPaddingAndBorder(axis, direction, widthSize);
    }

    public static FloatOptional BoundAxisWithinMinAndMax(
        Node node, Direction direction, FlexDirection axis,
        FloatOptional value, float axisSize, float widthSize)
    {
        FloatOptional min;
        FloatOptional max;

        if (FlexDirectionUtils.IsColumn(axis))
        {
            min = node.Style.ResolvedMinDimension(direction, Dimension.Height, axisSize, widthSize);
            max = node.Style.ResolvedMaxDimension(direction, Dimension.Height, axisSize, widthSize);
        }
        else
        {
            min = node.Style.ResolvedMinDimension(direction, Dimension.Width, axisSize, widthSize);
            max = node.Style.ResolvedMaxDimension(direction, Dimension.Width, axisSize, widthSize);
        }

        if (max >= new FloatOptional(0f) && value > max)
            return max;
        if (min >= new FloatOptional(0f) && value < min)
            return min;

        return value;
    }

    public static float BoundAxis(
        Node node, FlexDirection axis, Direction direction,
        float value, float axisSize, float widthSize)
    {
        return Comparison.MaxOrDefined(
            BoundAxisWithinMinAndMax(
                node, direction, axis, new FloatOptional(value), axisSize, widthSize).UnwrapOr(0f),
            PaddingAndBorderForAxis(node, axis, direction, widthSize));
    }

    // Legacy overloads used by AbsoluteLayout (without direction)
    public static FloatOptional BoundAxisWithinMinAndMax(
        Node node, FlexDirection axis, FloatOptional value, float axisSize)
    {
        return BoundAxisWithinMinAndMax(node, Direction.LTR, axis, value, axisSize, axisSize);
    }

    public static float BoundAxis(
        Node node, FlexDirection axis, float value, float axisSize, float widthSize)
    {
        return BoundAxis(node, axis, Direction.LTR, value, axisSize, widthSize);
    }
}
