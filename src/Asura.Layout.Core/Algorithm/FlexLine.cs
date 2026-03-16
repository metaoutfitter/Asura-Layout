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
        Node node, FlexDirection mainAxis, float mainAxisAvailableSize, int startIndex)
    {
        var line = new FlexLine
        {
            ItemsInFlow = new List<Node>(),
            SizeConsumed = 0f,
            NumberOfAutoMargins = 0,
            Layout = new FlexLineRunningLayout()
        };

        float sizeConsumed = 0f;
        int i = 0;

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

            // Calculate child's outer size on main axis (flex basis + margins)
            var childFlexBasis = child.Layout.ComputedFlexBasis.UnwrapOr(0f);
            var childMainMargin = child.GetLeadingMargin(mainAxis, mainAxisAvailableSize) +
                                  child.GetTrailingMargin(mainAxis, mainAxisAvailableSize);
            var childOuterSize = childFlexBasis + childMainMargin;

            // Check for wrap break (only if wrapping and not the first item on the line)
            if (node.Style.FlexWrap != Wrap.NoWrap &&
                Comparison.IsDefined(mainAxisAvailableSize) &&
                sizeConsumed + childOuterSize > mainAxisAvailableSize &&
                line.ItemsInFlow.Count > 0)
            {
                break;
            }

            sizeConsumed += childOuterSize;
            line.ItemsInFlow.Add(child);

            // Track flex grow/shrink factors
            var flexGrow = child.ResolveFlexGrow();
            if (flexGrow != 0f)
                line.Layout.TotalFlexGrowFactors += flexGrow;

            var flexShrink = child.ResolveFlexShrink();
            if (flexShrink != 0f)
                line.Layout.TotalFlexShrinkScaledFactors += flexShrink * childFlexBasis;

            // Count auto margins on main axis edges
            var flexStartEdge = FlexDirectionUtils.FlexStartEdge(mainAxis);
            var flexEndEdge = FlexDirectionUtils.FlexEndEdge(mainAxis);

            if (child.Style.IsMarginAuto(flexStartEdge))
                line.NumberOfAutoMargins++;
            if (child.Style.IsMarginAuto(flexEndEdge))
                line.NumberOfAutoMargins++;

            i++;
        }

        line.SizeConsumed = sizeConsumed;

        // Clamp total flex grow factors to minimum of 1 when positive but less than 1
        if (line.Layout.TotalFlexGrowFactors > 0 && line.Layout.TotalFlexGrowFactors < 1)
            line.Layout.TotalFlexGrowFactors = 1;

        return line;
    }
}
