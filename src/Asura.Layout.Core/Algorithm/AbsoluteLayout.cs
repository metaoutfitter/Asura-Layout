namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

internal static class AbsoluteLayoutAlgorithm
{
    /// <summary>
    /// Sets the position of an absolute child on the flex-start edge.
    /// </summary>
    private static void SetFlexStartLayoutPosition(
        Node child, FlexDirection axis, float containingBlockSize, Direction direction, float position)
    {
        var edge = TrailingPosition.LeadingEdge(
            FlexDirectionUtils.ResolveDirection(axis, direction));
        child.Layout.SetPosition(edge, position);
    }

    /// <summary>
    /// Sets the position on the flex-end edge.
    /// </summary>
    private static void SetFlexEndLayoutPosition(
        Node child, FlexDirection axis, float containingBlockSize, Direction direction, float position)
    {
        var edge = TrailingPosition.TrailingEdge(
            FlexDirectionUtils.ResolveDirection(axis, direction));
        child.Layout.SetPosition(edge, position);
    }

    /// <summary>
    /// Centers the child on the given axis.
    /// </summary>
    private static void SetCenterLayoutPosition(
        Node child, FlexDirection axis, float containingBlockSize, Direction direction)
    {
        var childSize = child.Layout.GetDimension(FlexDirectionUtils.Dimension(axis));
        var position = (containingBlockSize - childSize) / 2f;
        SetFlexStartLayoutPosition(child, axis, containingBlockSize, direction, position);
    }

    /// <summary>
    /// Justify an absolute child on the main axis based on justify-content.
    /// </summary>
    private static void JustifyAbsoluteChild(
        Node parent, Node child, FlexDirection mainAxis, Direction direction,
        float containingBlockWidth)
    {
        var justify = parent.Style.JustifyContent;
        switch (justify)
        {
            case Justify.FlexStart:
            case Justify.Start:
                SetFlexStartLayoutPosition(child, mainAxis, containingBlockWidth, direction,
                    parent.GetLeadingBorder(mainAxis) + child.GetLeadingMargin(mainAxis, containingBlockWidth));
                break;
            case Justify.FlexEnd:
            case Justify.End:
                SetFlexEndLayoutPosition(child, mainAxis, containingBlockWidth, direction,
                    parent.GetTrailingBorder(mainAxis) + child.GetTrailingMargin(mainAxis, containingBlockWidth));
                break;
            case Justify.Center:
                SetCenterLayoutPosition(child, mainAxis, containingBlockWidth, direction);
                break;
            default:
                SetFlexStartLayoutPosition(child, mainAxis, containingBlockWidth, direction,
                    parent.GetLeadingBorder(mainAxis) + child.GetLeadingMargin(mainAxis, containingBlockWidth));
                break;
        }
    }

    /// <summary>
    /// Align an absolute child on the cross axis.
    /// </summary>
    private static void AlignAbsoluteChild(
        Node parent, Node child, FlexDirection crossAxis, Direction direction,
        float containingBlockWidth)
    {
        var align = AlignUtils.ResolveChildAlignment(parent, child);
        switch (align)
        {
            case Align.FlexStart:
            case Align.Start:
                SetFlexStartLayoutPosition(child, crossAxis, containingBlockWidth, direction,
                    parent.GetLeadingBorder(crossAxis) + child.GetLeadingMargin(crossAxis, containingBlockWidth));
                break;
            case Align.FlexEnd:
            case Align.End:
                SetFlexEndLayoutPosition(child, crossAxis, containingBlockWidth, direction,
                    parent.GetTrailingBorder(crossAxis) + child.GetTrailingMargin(crossAxis, containingBlockWidth));
                break;
            case Align.Center:
                SetCenterLayoutPosition(child, crossAxis, containingBlockWidth, direction);
                break;
            case Align.Stretch:
                SetFlexStartLayoutPosition(child, crossAxis, containingBlockWidth, direction,
                    parent.GetLeadingBorder(crossAxis) + child.GetLeadingMargin(crossAxis, containingBlockWidth));
                break;
            default:
                SetFlexStartLayoutPosition(child, crossAxis, containingBlockWidth, direction,
                    parent.GetLeadingBorder(crossAxis) + child.GetLeadingMargin(crossAxis, containingBlockWidth));
                break;
        }
    }

    /// <summary>
    /// Position an absolute child on a single axis based on insets.
    /// </summary>
    private static void PositionAbsoluteChild(
        Node containingNode, Node parent, Node child,
        FlexDirection axis, bool isMainAxis,
        float containingBlockSize, float containingBlockInnerSize,
        Direction direction)
    {
        var leadingPosition = child.GetLeadingPosition(axis, containingBlockSize);
        var trailingPosition = child.GetTrailingPosition(axis, containingBlockSize);
        var isLeadingDefined = leadingPosition.IsDefined;
        var isTrailingDefined = trailingPosition.IsDefined;

        if (isLeadingDefined)
        {
            // Position from leading edge
            SetFlexStartLayoutPosition(child, axis, containingBlockSize, direction,
                leadingPosition.Unwrap() +
                containingNode.GetLeadingBorder(axis) +
                child.GetLeadingMargin(axis, containingBlockSize));
        }
        else if (isTrailingDefined)
        {
            // Position from trailing edge
            var childSize = child.Layout.GetDimension(FlexDirectionUtils.Dimension(axis));
            SetFlexStartLayoutPosition(child, axis, containingBlockSize, direction,
                containingBlockSize -
                trailingPosition.Unwrap() -
                containingNode.GetTrailingBorder(axis) -
                child.GetTrailingMargin(axis, containingBlockSize) -
                childSize);
        }
        else
        {
            // No insets defined — use justify/align
            if (isMainAxis)
                JustifyAbsoluteChild(parent, child, axis, direction, containingBlockSize);
            else
                AlignAbsoluteChild(parent, child, axis, direction, containingBlockSize);
        }
    }

    /// <summary>
    /// Layout a single absolute child (resolve dimensions + position).
    /// </summary>
    public static void LayoutAbsoluteChild(
        Node containingNode, Node parent, Node child,
        float containingBlockWidth, float containingBlockHeight,
        SizingMode widthSizingMode, Direction direction,
        uint generationCount, uint depth, uint totalNodeCount)
    {
        var mainAxis = FlexDirectionUtils.ResolveDirection(parent.Style.FlexDirection, direction);
        var crossAxis = FlexDirectionUtils.CrossDirection(mainAxis);

        // Determine child's width/height based on insets + dimensions
        var childWidth = ResolveAbsoluteChildDimension(child, containingBlockWidth, containingBlockHeight, Dimension.Width);
        var childHeight = ResolveAbsoluteChildDimension(child, containingBlockWidth, containingBlockHeight, Dimension.Height);

        // If both insets are defined and dimension is not set, compute dimension from insets
        if (childWidth.IsUndefined &&
            child.GetLeadingPosition(FlexDirection.Row, containingBlockWidth).IsDefined &&
            child.GetTrailingPosition(FlexDirection.Row, containingBlockWidth).IsDefined)
        {
            var leadingPos = child.GetLeadingPosition(FlexDirection.Row, containingBlockWidth).Unwrap();
            var trailingPos = child.GetTrailingPosition(FlexDirection.Row, containingBlockWidth).Unwrap();
            var leadingMargin = child.GetLeadingMargin(FlexDirection.Row, containingBlockWidth);
            var trailingMargin = child.GetTrailingMargin(FlexDirection.Row, containingBlockWidth);
            childWidth = new FloatOptional(
                containingBlockWidth - leadingPos - trailingPos -
                leadingMargin - trailingMargin -
                containingNode.GetLeadingBorder(FlexDirection.Row) -
                containingNode.GetTrailingBorder(FlexDirection.Row));
        }

        if (childHeight.IsUndefined &&
            child.GetLeadingPosition(FlexDirection.Column, containingBlockHeight).IsDefined &&
            child.GetTrailingPosition(FlexDirection.Column, containingBlockHeight).IsDefined)
        {
            var leadingPos = child.GetLeadingPosition(FlexDirection.Column, containingBlockHeight).Unwrap();
            var trailingPos = child.GetTrailingPosition(FlexDirection.Column, containingBlockHeight).Unwrap();
            var leadingMargin = child.GetLeadingMargin(FlexDirection.Column, containingBlockHeight);
            var trailingMargin = child.GetTrailingMargin(FlexDirection.Column, containingBlockHeight);
            childHeight = new FloatOptional(
                containingBlockHeight - leadingPos - trailingPos -
                leadingMargin - trailingMargin -
                containingNode.GetLeadingBorder(FlexDirection.Column) -
                containingNode.GetTrailingBorder(FlexDirection.Column));
        }

        // Set resolved dimensions (measure will be called from CalculateLayout later)
        if (childWidth.IsDefined)
        {
            child.Layout.SetDimension(Dimension.Width,
                BoundAxisUtils.BoundAxis(child, FlexDirection.Row,
                    childWidth.Unwrap(), containingBlockWidth, containingBlockWidth));
        }

        if (childHeight.IsDefined)
        {
            child.Layout.SetDimension(Dimension.Height,
                BoundAxisUtils.BoundAxis(child, FlexDirection.Column,
                    childHeight.Unwrap(), containingBlockHeight, containingBlockWidth));
        }

        // Position the child on main axis
        PositionAbsoluteChild(containingNode, parent, child, mainAxis, true,
            FlexDirectionUtils.IsRow(mainAxis) ? containingBlockWidth : containingBlockHeight,
            FlexDirectionUtils.IsRow(mainAxis) ? containingBlockWidth : containingBlockHeight,
            direction);

        // Position the child on cross axis
        PositionAbsoluteChild(containingNode, parent, child, crossAxis, false,
            FlexDirectionUtils.IsRow(crossAxis) ? containingBlockWidth : containingBlockHeight,
            FlexDirectionUtils.IsRow(crossAxis) ? containingBlockWidth : containingBlockHeight,
            direction);
    }

    /// <summary>
    /// Recursively layout absolute descendants.
    /// </summary>
    public static void LayoutAbsoluteDescendants(
        Node containingNode, Node currentNode,
        SizingMode widthSizingMode, Direction direction,
        float containingBlockWidth, float containingBlockHeight,
        uint generationCount, uint depth, uint totalNodeCount)
    {
        for (int i = 0; i < currentNode.GetDirectChildCount(); i++)
        {
            var child = currentNode.GetChild(i);

            if (child.Style.Display == Display.Contents)
            {
                // Recurse into contents nodes
                LayoutAbsoluteDescendants(containingNode, child,
                    widthSizingMode, direction,
                    containingBlockWidth, containingBlockHeight,
                    generationCount, depth, totalNodeCount);
                continue;
            }

            if (child.Style.PositionType != PositionType.Absolute)
                continue;

            // Only layout if this child's containing block is the current containing node
            var childContainingBlock = child.Owner;
            while (childContainingBlock != null &&
                   childContainingBlock != containingNode &&
                   !childContainingBlock.AlwaysFormsContainingBlock &&
                   childContainingBlock.Style.PositionType != PositionType.Absolute)
            {
                childContainingBlock = childContainingBlock.Owner;
            }

            if (childContainingBlock == containingNode || childContainingBlock == null)
            {
                LayoutAbsoluteChild(containingNode, currentNode, child,
                    containingBlockWidth, containingBlockHeight,
                    widthSizingMode, direction,
                    generationCount, depth + 1, totalNodeCount);
            }
        }
    }

    private static FloatOptional ResolveAbsoluteChildDimension(
        Node child, float containingBlockWidth, float containingBlockHeight, Dimension dimension)
    {
        var styleDim = child.Style.GetDimension(dimension);
        var referenceSize = dimension == Dimension.Width ? containingBlockWidth : containingBlockHeight;
        return styleDim.Resolve(referenceSize);
    }
}
