namespace Asura.Layout.Core.Algorithm;

using System.Collections.Concurrent;
using System.Collections.Generic;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Numeric;

/// <summary>
/// Running totals updated during flex distribution passes.
/// </summary>
internal struct FlexLineRunningLayout
{
    public float TotalFlexGrowFactors;
    public float TotalFlexShrinkScaledFactors;
    public float RemainingFreeSpace;
    public float MainDim;
    public float CrossDim;
}

/// <summary>
/// Represents a single line of items in a flex container.
/// Produced by <see cref="FlexLineCalculator.CalculateFlexLine"/>.
/// </summary>
internal struct FlexLine
{
    private static readonly ConcurrentBag<List<Node>> s_listPool = new();

    public List<Node> ItemsInFlow;
    public float SizeConsumed;
    public int NumberOfAutoMargins;
    public FlexLineRunningLayout Layout;

    public static List<Node> RentList()
    {
        if (s_listPool.TryTake(out var list))
        {
            list.Clear();
            return list;
        }
        return new List<Node>(16);
    }

    public static void ReturnList(List<Node> list)
    {
        list.Clear();
        s_listPool.Add(list);
    }
}

/// <summary>
/// Breaks children of a flex container into lines based on available space
/// and the flex-wrap setting. Mirrors yoga::calculateFlexLine.
/// </summary>
internal static class FlexLineCalculator
{
    public static FlexLine CalculateFlexLine(
        Node node,
        Direction ownerDirection,
        float ownerWidth,
        float mainAxisOwnerSize,
        float availableInnerWidth,
        float availableInnerMainDim,
        ref int startIndex,
        int lineCount)
    {
        var direction = node.ResolveDirection(ownerDirection);
        var mainAxis = FlexDirectionUtils.ResolveDirection(node.Style.FlexDirection, direction);
        bool isNodeFlexWrap = node.Style.FlexWrap != Wrap.NoWrap;
        float gap = node.Style.ComputeGapForAxis(mainAxis, availableInnerMainDim);

        var line = new FlexLine
        {
            ItemsInFlow = FlexLine.RentList(),
            SizeConsumed = 0f,
            NumberOfAutoMargins = 0,
            Layout = new FlexLineRunningLayout()
        };

        float sizeConsumed = 0f;
        float sizeConsumedIncludingMinConstraint = 0f;
        int i = 0;
        Node? firstElementInLine = null;

        foreach (var child in node.GetLayoutableChildren())
        {
            if (i < startIndex) { i++; continue; }

            // Skip absolute positioned children and display:none
            if (child.Style.Display == Display.None ||
                child.Style.PositionType == PositionType.Absolute)
            {
                i++;
                continue;
            }

            if (firstElementInLine == null)
                firstElementInLine = child;

            // Count auto margins on main axis edges
            if (child.Style.FlexStartMarginIsAuto(mainAxis, ownerDirection))
                line.NumberOfAutoMargins++;
            if (child.Style.FlexEndMarginIsAuto(mainAxis, ownerDirection))
                line.NumberOfAutoMargins++;

            child.LineIndex = lineCount;

            var childMainMargin = child.Style.ComputeMarginForAxis(mainAxis, availableInnerWidth);
            float childLeadingGapMainAxis = (child == firstElementInLine) ? 0f : gap;

            float flexBasisWithMinAndMaxConstraints =
                BoundAxisUtils.BoundAxisWithinMinAndMax(
                    child, direction, mainAxis,
                    child.Layout.ComputedFlexBasis,
                    mainAxisOwnerSize, ownerWidth).UnwrapOr(0f);

            // Check for wrap break (only if wrapping and not the first item on the line)
            if (sizeConsumedIncludingMinConstraint + flexBasisWithMinAndMaxConstraints +
                    childMainMargin + childLeadingGapMainAxis > availableInnerMainDim &&
                isNodeFlexWrap && line.ItemsInFlow.Count > 0)
            {
                break;
            }

            sizeConsumedIncludingMinConstraint += flexBasisWithMinAndMaxConstraints +
                childMainMargin + childLeadingGapMainAxis;
            sizeConsumed += flexBasisWithMinAndMaxConstraints +
                childMainMargin + childLeadingGapMainAxis;

            line.ItemsInFlow.Add(child);

            // Track flex grow/shrink factors
            if (child.IsNodeFlexible())
            {
                var flexGrow = child.ResolveFlexGrow();
                var layout = line.Layout;
                layout.TotalFlexGrowFactors += flexGrow;

                var flexShrink = child.ResolveFlexShrink();
                layout.TotalFlexShrinkScaledFactors += (-flexShrink * child.Layout.ComputedFlexBasis.UnwrapOr(0f));
                line.Layout = layout;
            }

            i++;
        }

        startIndex = i;
        line.SizeConsumed = sizeConsumed;

        // The total flex factor needs to be floored to 1.
        if (line.Layout.TotalFlexGrowFactors > 0 && line.Layout.TotalFlexGrowFactors < 1)
        {
            var layout = line.Layout;
            layout.TotalFlexGrowFactors = 1;
            line.Layout = layout;
        }

        // The total flex shrink factor needs to be floored to 1.
        if (line.Layout.TotalFlexShrinkScaledFactors > 0 && line.Layout.TotalFlexShrinkScaledFactors < 1)
        {
            var layout = line.Layout;
            layout.TotalFlexShrinkScaledFactors = 1;
            line.Layout = layout;
        }

        return line;
    }

    /// <summary>
    /// Legacy overload for simpler call sites.
    /// </summary>
    public static FlexLine CalculateFlexLine(
        Node node, FlexDirection mainAxis, float mainAxisAvailableSize, int startIndex)
    {
        int idx = startIndex;
        return CalculateFlexLine(node, Direction.LTR, 0f, mainAxisAvailableSize, mainAxisAvailableSize,
            mainAxisAvailableSize, ref idx, 0);
    }
}
