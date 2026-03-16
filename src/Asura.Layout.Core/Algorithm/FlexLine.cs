namespace Asura.Layout.Core.Algorithm;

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
    public List<Node> ItemsInFlow;
    public float SizeConsumed;
    public int NumberOfAutoMargins;
    public FlexLineRunningLayout Layout;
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
        var mainAxis = FlexDirectionUtils.ResolveDirection(node.Style.FlexDirection,
            node.ResolveDirection(ownerDirection));

        var line = new FlexLine
        {
            ItemsInFlow = new List<Node>(),
            SizeConsumed = 0f,
            NumberOfAutoMargins = 0,
            Layout = new FlexLineRunningLayout()
        };

        float sizeConsumed = 0f;
        int i = 0;
        int itemsSeen = 0;

        foreach (var child in node.GetLayoutableChildren())
        {
            if (i < startIndex) { i++; continue; }

            // Skip absolute positioned children
            if (child.Style.PositionType == PositionType.Absolute)
            {
                i++;
                continue;
            }

            // Skip display:none children
            if (child.Style.Display == Display.None)
            {
                i++;
                continue;
            }

            child.LineIndex = lineCount;

            // Calculate child's outer size on main axis (flex basis + margins)
            var childFlexBasis = child.Layout.ComputedFlexBasis.UnwrapOr(0f);
            var childMainMargin = child.Style.ComputeMarginForAxis(mainAxis, availableInnerWidth);

            // Add gap between items (not before first)
            float gap = 0f;
            if (line.ItemsInFlow.Count > 0)
            {
                gap = node.Style.ComputeGapForAxis(mainAxis, availableInnerMainDim);
            }

            var childOuterSize = childFlexBasis + childMainMargin;

            // Check for wrap break (only if wrapping and not the first item on the line)
            if (node.Style.FlexWrap != Wrap.NoWrap &&
                Comparison.IsDefined(availableInnerMainDim) &&
                sizeConsumed + childOuterSize + gap > availableInnerMainDim &&
                line.ItemsInFlow.Count > 0)
            {
                break;
            }

            sizeConsumed += childOuterSize + gap;
            line.ItemsInFlow.Add(child);

            // Track flex grow/shrink factors
            if (child.IsNodeFlexible())
            {
                var flexGrow = child.ResolveFlexGrow();
                var layout = line.Layout;
                layout.TotalFlexGrowFactors += flexGrow;

                var flexShrink = child.ResolveFlexShrink();
                layout.TotalFlexShrinkScaledFactors += (-flexShrink * childFlexBasis);
                line.Layout = layout;
            }

            // Count auto margins on main axis edges
            if (child.Style.FlexStartMarginIsAuto(mainAxis, node.Layout.Direction))
                line.NumberOfAutoMargins++;
            if (child.Style.FlexEndMarginIsAuto(mainAxis, node.Layout.Direction))
                line.NumberOfAutoMargins++;

            i++;
            itemsSeen++;
        }

        startIndex = i;
        line.SizeConsumed = sizeConsumed;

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
