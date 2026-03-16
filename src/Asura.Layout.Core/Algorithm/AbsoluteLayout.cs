namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

internal static class AbsoluteLayoutAlgorithm
{
    /// <summary>
    /// Given an offset to an edge, returns the offset to the opposite edge on the
    /// same axis. This assumes that the width/height of both nodes is determined at
    /// this point.
    /// </summary>
    private static float GetPositionOfOppositeEdge(
        float position, FlexDirection axis, Node containingNode, Node node)
    {
        return containingNode.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis)) -
            node.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis)) -
            position;
    }

    /// <summary>
    /// Sets the position of an absolute child on the flex-start edge.
    /// Matches C++ setFlexStartLayoutPosition.
    /// </summary>
    private static void SetFlexStartLayoutPosition(
        Node parent, Node child, Direction direction,
        FlexDirection axis, float containingBlockWidth)
    {
        float position = child.Style.ComputeFlexStartMarginFloat(axis, direction, containingBlockWidth) +
            parent.Layout.GetBorder(FlexDirectionUtils.FlexStartPhysicalEdge(axis));

        // Absolute positioned items are positioned relative to the padding edge
        if (!child.HasErrata(Errata.AbsolutePositionWithoutInsetsExcludesPadding))
        {
            position += parent.Layout.GetPadding(FlexDirectionUtils.FlexStartPhysicalEdge(axis));
        }

        child.SetLayoutPosition(position, FlexDirectionUtils.FlexStartPhysicalEdge(axis));
    }

    /// <summary>
    /// Sets the position on the flex-end edge, converting to flex-start position.
    /// Matches C++ setFlexEndLayoutPosition.
    /// </summary>
    private static void SetFlexEndLayoutPosition(
        Node parent, Node child, Direction direction,
        FlexDirection axis, float containingBlockWidth)
    {
        float flexEndPosition = parent.Layout.GetBorder(FlexDirectionUtils.FlexEndPhysicalEdge(axis)) +
            child.Style.ComputeFlexEndMarginFloat(axis, direction, containingBlockWidth);

        if (!child.HasErrata(Errata.AbsolutePositionWithoutInsetsExcludesPadding))
        {
            flexEndPosition += parent.Layout.GetPadding(FlexDirectionUtils.FlexEndPhysicalEdge(axis));
        }

        child.SetLayoutPosition(
            GetPositionOfOppositeEdge(flexEndPosition, axis, parent, child),
            FlexDirectionUtils.FlexStartPhysicalEdge(axis));
    }

    /// <summary>
    /// Centers the child on the given axis.
    /// Matches C++ setCenterLayoutPosition.
    /// </summary>
    private static void SetCenterLayoutPosition(
        Node parent, Node child, Direction direction,
        FlexDirection axis, float containingBlockWidth)
    {
        float parentContentBoxSize =
            parent.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis)) -
            parent.Layout.GetBorder(FlexDirectionUtils.FlexStartPhysicalEdge(axis)) -
            parent.Layout.GetBorder(FlexDirectionUtils.FlexEndPhysicalEdge(axis));

        if (!child.HasErrata(Errata.AbsolutePositionWithoutInsetsExcludesPadding))
        {
            parentContentBoxSize -= parent.Layout.GetPadding(FlexDirectionUtils.FlexStartPhysicalEdge(axis));
            parentContentBoxSize -= parent.Layout.GetPadding(FlexDirectionUtils.FlexEndPhysicalEdge(axis));
        }

        float childOuterSize =
            child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis)) +
            child.Style.ComputeMarginForAxis(axis, containingBlockWidth);

        float position = (parentContentBoxSize - childOuterSize) / 2.0f +
            parent.Layout.GetBorder(FlexDirectionUtils.FlexStartPhysicalEdge(axis)) +
            child.Style.ComputeFlexStartMarginFloat(axis, direction, containingBlockWidth);

        if (!child.HasErrata(Errata.AbsolutePositionWithoutInsetsExcludesPadding))
        {
            position += parent.Layout.GetPadding(FlexDirectionUtils.FlexStartPhysicalEdge(axis));
        }

        child.SetLayoutPosition(position, FlexDirectionUtils.FlexStartPhysicalEdge(axis));
    }

    /// <summary>
    /// Justify an absolute child on the main axis based on justify-content.
    /// Matches C++ justifyAbsoluteChild.
    /// </summary>
    private static void JustifyAbsoluteChild(
        Node parent, Node child, Direction direction,
        FlexDirection mainAxis, float containingBlockWidth)
    {
        var justify = parent.Style.JustifyContent;
        switch (justify)
        {
            case Justify.Start:
            case Justify.Auto:
            case Justify.Stretch:
            case Justify.FlexStart:
            case Justify.SpaceBetween:
                SetFlexStartLayoutPosition(parent, child, direction, mainAxis, containingBlockWidth);
                break;
            case Justify.End:
            case Justify.FlexEnd:
                SetFlexEndLayoutPosition(parent, child, direction, mainAxis, containingBlockWidth);
                break;
            case Justify.Center:
            case Justify.SpaceAround:
            case Justify.SpaceEvenly:
                SetCenterLayoutPosition(parent, child, direction, mainAxis, containingBlockWidth);
                break;
            default:
                SetFlexStartLayoutPosition(parent, child, direction, mainAxis, containingBlockWidth);
                break;
        }
    }

    /// <summary>
    /// Align an absolute child on the cross axis.
    /// Matches C++ alignAbsoluteChild.
    /// </summary>
    private static void AlignAbsoluteChild(
        Node parent, Node child, Direction direction,
        FlexDirection crossAxis, float containingBlockWidth)
    {
        var itemAlign = AlignUtils.ResolveChildAlignment(parent, child);
        var parentWrap = parent.Style.FlexWrap;
        if (parentWrap == Wrap.WrapReverse)
        {
            if (itemAlign == Align.FlexEnd)
                itemAlign = Align.FlexStart;
            else if (itemAlign != Align.Center)
                itemAlign = Align.FlexEnd;
        }

        switch (itemAlign)
        {
            case Align.Start:
            case Align.Auto:
            case Align.FlexStart:
            case Align.Baseline:
            case Align.SpaceAround:
            case Align.SpaceBetween:
            case Align.Stretch:
            case Align.SpaceEvenly:
                SetFlexStartLayoutPosition(parent, child, direction, crossAxis, containingBlockWidth);
                break;
            case Align.End:
            case Align.FlexEnd:
                SetFlexEndLayoutPosition(parent, child, direction, crossAxis, containingBlockWidth);
                break;
            case Align.Center:
                SetCenterLayoutPosition(parent, child, direction, crossAxis, containingBlockWidth);
                break;
            default:
                SetFlexStartLayoutPosition(parent, child, direction, crossAxis, containingBlockWidth);
                break;
        }
    }

    /// <summary>
    /// Position an absolute child on a single axis based on insets.
    /// Matches C++ positionAbsoluteChild. Uses inline-start/inline-end positions.
    /// </summary>
    private static void PositionAbsoluteChild(
        Node containingNode, Node parent, Node child,
        Direction direction, FlexDirection axis, bool isMainAxis,
        float containingBlockWidth, float containingBlockHeight)
    {
        bool isAxisRow = FlexDirectionUtils.IsRow(axis);
        float containingBlockSize = isAxisRow ? containingBlockWidth : containingBlockHeight;

        if (child.Style.IsInlineStartPositionDefined(axis, direction) &&
            !child.Style.IsInlineStartPositionAuto(axis, direction))
        {
            float positionRelativeToInlineStart =
                child.Style.ComputeInlineStartPosition(axis, direction, containingBlockSize) +
                containingNode.Style.ComputeInlineStartBorderFloat(axis, direction) +
                child.Style.ComputeInlineStartMarginFloat(axis, direction, containingBlockSize);

            float positionRelativeToFlexStart =
                FlexDirectionUtils.InlineStartEdge(axis, direction) != FlexDirectionUtils.FlexStartEdge(axis)
                ? GetPositionOfOppositeEdge(positionRelativeToInlineStart, axis, containingNode, child)
                : positionRelativeToInlineStart;

            child.SetLayoutPosition(positionRelativeToFlexStart, FlexDirectionUtils.FlexStartPhysicalEdge(axis));
        }
        else if (child.Style.IsInlineEndPositionDefined(axis, direction) &&
                 !child.Style.IsInlineEndPositionAuto(axis, direction))
        {
            float positionRelativeToInlineStart =
                containingNode.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis)) -
                child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis)) -
                containingNode.Style.ComputeInlineEndBorderFloat(axis, direction) -
                child.Style.ComputeInlineEndMarginFloat(axis, direction, containingBlockSize) -
                child.Style.ComputeInlineEndPosition(axis, direction, containingBlockSize);

            float positionRelativeToFlexStart =
                FlexDirectionUtils.InlineStartEdge(axis, direction) != FlexDirectionUtils.FlexStartEdge(axis)
                ? GetPositionOfOppositeEdge(positionRelativeToInlineStart, axis, containingNode, child)
                : positionRelativeToInlineStart;

            child.SetLayoutPosition(positionRelativeToFlexStart, FlexDirectionUtils.FlexStartPhysicalEdge(axis));
        }
        else
        {
            if (isMainAxis)
                JustifyAbsoluteChild(parent, child, direction, axis, containingBlockWidth);
            else
                AlignAbsoluteChild(parent, child, direction, axis, containingBlockWidth);
        }
    }

    /// <summary>
    /// Layout a single absolute child (resolve dimensions + position).
    /// Matches C++ layoutAbsoluteChild.
    /// </summary>
    public static void LayoutAbsoluteChild(
        Node containingNode, Node parent, Node child,
        float containingBlockWidth, float containingBlockHeight,
        SizingMode widthSizingMode, Direction direction,
        ref LayoutData layoutMarkerData,
        uint depth, uint generationCount)
    {
        var mainAxis = FlexDirectionUtils.ResolveDirection(parent.Style.FlexDirection, direction);
        var crossAxis = FlexDirectionUtils.ResolveCrossDirection(mainAxis, direction);
        bool isMainAxisRow = FlexDirectionUtils.IsRow(mainAxis);

        float childWidth = float.NaN;
        float childHeight = float.NaN;
        SizingMode childWidthSizingMode = SizingMode.MaxContent;
        SizingMode childHeightSizingMode = SizingMode.MaxContent;

        float marginRow = child.Style.ComputeMarginForAxis(FlexDirection.Row, containingBlockWidth);
        float marginColumn = child.Style.ComputeMarginForAxis(FlexDirection.Column, containingBlockWidth);

        if (child.HasDefiniteLength(Dimension.Width, containingBlockWidth))
        {
            childWidth = child.GetResolvedDimension(direction, Dimension.Width,
                containingBlockWidth, containingBlockWidth).UnwrapOr(float.NaN) + marginRow;
        }
        else
        {
            // Compute width from insets if both are defined
            if (child.Style.IsFlexStartPositionDefined(FlexDirection.Row, direction) &&
                child.Style.IsFlexEndPositionDefined(FlexDirection.Row, direction) &&
                !child.Style.IsFlexStartPositionAuto(FlexDirection.Row, direction) &&
                !child.Style.IsFlexEndPositionAuto(FlexDirection.Row, direction))
            {
                childWidth =
                    containingNode.Layout.GetMeasuredDimension(Dimension.Width) -
                    (containingNode.Style.ComputeFlexStartBorderFloat(FlexDirection.Row, direction) +
                     containingNode.Style.ComputeFlexEndBorderFloat(FlexDirection.Row, direction)) -
                    (child.Style.ComputeFlexStartPosition(FlexDirection.Row, direction, containingBlockWidth) +
                     child.Style.ComputeFlexEndPosition(FlexDirection.Row, direction, containingBlockWidth));
                childWidth = BoundAxisUtils.BoundAxis(child, FlexDirection.Row, direction,
                    childWidth, containingBlockWidth, containingBlockWidth);
            }
        }

        if (child.HasDefiniteLength(Dimension.Height, containingBlockHeight))
        {
            childHeight = child.GetResolvedDimension(direction, Dimension.Height,
                containingBlockHeight, containingBlockWidth).UnwrapOr(float.NaN) + marginColumn;
        }
        else
        {
            // Compute height from insets if both are defined
            if (child.Style.IsFlexStartPositionDefined(FlexDirection.Column, direction) &&
                child.Style.IsFlexEndPositionDefined(FlexDirection.Column, direction) &&
                !child.Style.IsFlexStartPositionAuto(FlexDirection.Column, direction) &&
                !child.Style.IsFlexEndPositionAuto(FlexDirection.Column, direction))
            {
                childHeight =
                    containingNode.Layout.GetMeasuredDimension(Dimension.Height) -
                    (containingNode.Style.ComputeFlexStartBorderFloat(FlexDirection.Column, direction) +
                     containingNode.Style.ComputeFlexEndBorderFloat(FlexDirection.Column, direction)) -
                    (child.Style.ComputeFlexStartPosition(FlexDirection.Column, direction, containingBlockHeight) +
                     child.Style.ComputeFlexEndPosition(FlexDirection.Column, direction, containingBlockHeight));
                childHeight = BoundAxisUtils.BoundAxis(child, FlexDirection.Column, direction,
                    childHeight, containingBlockHeight, containingBlockWidth);
            }
        }

        // Aspect ratio
        var childStyle = child.Style;
        if (Comparison.IsUndefined(childWidth) != Comparison.IsUndefined(childHeight))
        {
            if (childStyle.AspectRatio.IsDefined)
            {
                if (Comparison.IsUndefined(childWidth))
                {
                    childWidth = marginRow +
                        (childHeight - marginColumn) * childStyle.AspectRatio.Unwrap();
                }
                else if (Comparison.IsUndefined(childHeight))
                {
                    childHeight = marginColumn +
                        (childWidth - marginRow) / childStyle.AspectRatio.Unwrap();
                }
            }
        }

        // If still missing one or both dimensions, measure the content
        if (Comparison.IsUndefined(childWidth) || Comparison.IsUndefined(childHeight))
        {
            childWidthSizingMode = Comparison.IsUndefined(childWidth)
                ? SizingMode.MaxContent : SizingMode.StretchFit;
            childHeightSizingMode = Comparison.IsUndefined(childHeight)
                ? SizingMode.MaxContent : SizingMode.StretchFit;

            if (!isMainAxisRow && Comparison.IsUndefined(childWidth) &&
                widthSizingMode != SizingMode.MaxContent &&
                Comparison.IsDefined(containingBlockWidth) && containingBlockWidth > 0)
            {
                childWidth = containingBlockWidth;
                childWidthSizingMode = SizingMode.FitContent;
            }

            LayoutAlgorithm.CalculateLayoutInternal(
                child, childWidth, childHeight, direction,
                childWidthSizingMode, childHeightSizingMode,
                containingBlockWidth, containingBlockHeight,
                false, LayoutPassReason.AbsMeasureChild,
                ref layoutMarkerData, depth, generationCount);

            childWidth = child.Layout.GetMeasuredDimension(Dimension.Width) +
                child.Style.ComputeMarginForAxis(FlexDirection.Row, containingBlockWidth);
            childHeight = child.Layout.GetMeasuredDimension(Dimension.Height) +
                child.Style.ComputeMarginForAxis(FlexDirection.Column, containingBlockWidth);
        }

        LayoutAlgorithm.CalculateLayoutInternal(
            child, childWidth, childHeight, direction,
            SizingMode.StretchFit, SizingMode.StretchFit,
            containingBlockWidth, containingBlockHeight,
            true, LayoutPassReason.AbsLayout,
            ref layoutMarkerData, depth, generationCount);

        PositionAbsoluteChild(containingNode, parent, child, direction,
            mainAxis, true, containingBlockWidth, containingBlockHeight);
        PositionAbsoluteChild(containingNode, parent, child, direction,
            crossAxis, false, containingBlockWidth, containingBlockHeight);
    }

    /// <summary>
    /// Recursively layout absolute descendants.
    /// Matches C++ layoutAbsoluteDescendants.
    /// </summary>
    public static void LayoutAbsoluteDescendants(
        Node containingNode, Node currentNode,
        SizingMode widthSizingMode, Direction currentNodeDirection,
        ref LayoutData layoutMarkerData,
        uint currentDepth, uint generationCount,
        float currentNodeLeftOffsetFromContainingBlock,
        float currentNodeTopOffsetFromContainingBlock,
        float containingNodeAvailableInnerWidth,
        float containingNodeAvailableInnerHeight)
    {
        foreach (var child in currentNode.GetLayoutableChildren())
        {
            if (child.Style.Display == Display.None)
            {
                continue;
            }
            else if (child.Style.PositionType == PositionType.Absolute)
            {
                float containingBlockWidth =
                    containingNode.Layout.GetMeasuredDimension(Dimension.Width) -
                    containingNode.Style.ComputeBorderForAxis(FlexDirection.Row);
                float containingBlockHeight =
                    containingNode.Layout.GetMeasuredDimension(Dimension.Height) -
                    containingNode.Style.ComputeBorderForAxis(FlexDirection.Column);

                LayoutAbsoluteChild(
                    containingNode, currentNode, child,
                    containingBlockWidth, containingBlockHeight,
                    widthSizingMode, currentNodeDirection,
                    ref layoutMarkerData,
                    currentDepth, generationCount);

                // Set trailing positions for absolute children
                var parentMainAxis = FlexDirectionUtils.ResolveDirection(
                    currentNode.Style.FlexDirection, currentNodeDirection);
                var parentCrossAxis = FlexDirectionUtils.ResolveCrossDirection(
                    parentMainAxis, currentNodeDirection);

                if (FlexDirectionUtils.NeedsTrailingPosition(parentMainAxis))
                {
                    bool mainInsetsDefined = FlexDirectionUtils.IsRow(parentMainAxis)
                        ? child.Style.HorizontalInsetsDefined
                        : child.Style.VerticalInsetsDefined;
                    TrailingPosition.SetChildTrailingPosition(
                        mainInsetsDefined ? containingNode : currentNode,
                        child, parentMainAxis);
                }
                if (FlexDirectionUtils.NeedsTrailingPosition(parentCrossAxis))
                {
                    bool crossInsetsDefined = FlexDirectionUtils.IsRow(parentCrossAxis)
                        ? child.Style.HorizontalInsetsDefined
                        : child.Style.VerticalInsetsDefined;
                    TrailingPosition.SetChildTrailingPosition(
                        crossInsetsDefined ? containingNode : currentNode,
                        child, parentCrossAxis);
                }

                // Adjust positions for nested containing blocks
                float childLeftPosition = child.Layout.GetPosition(PhysicalEdge.Left);
                float childTopPosition = child.Layout.GetPosition(PhysicalEdge.Top);

                float childLeftOffsetFromParent = child.Style.HorizontalInsetsDefined
                    ? (childLeftPosition - currentNodeLeftOffsetFromContainingBlock)
                    : childLeftPosition;
                float childTopOffsetFromParent = child.Style.VerticalInsetsDefined
                    ? (childTopPosition - currentNodeTopOffsetFromContainingBlock)
                    : childTopPosition;

                child.SetLayoutPosition(childLeftOffsetFromParent, PhysicalEdge.Left);
                child.SetLayoutPosition(childTopOffsetFromParent, PhysicalEdge.Top);
            }
            else if (child.Style.PositionType == PositionType.Static &&
                     !child.AlwaysFormsContainingBlock)
            {
                Direction childDirection = child.ResolveDirection(currentNodeDirection);

                float childLeftOffsetFromContainingBlock =
                    currentNodeLeftOffsetFromContainingBlock +
                    child.Layout.GetPosition(PhysicalEdge.Left);
                float childTopOffsetFromContainingBlock =
                    currentNodeTopOffsetFromContainingBlock +
                    child.Layout.GetPosition(PhysicalEdge.Top);

                LayoutAbsoluteDescendants(
                    containingNode, child,
                    widthSizingMode, childDirection,
                    ref layoutMarkerData,
                    currentDepth + 1, generationCount,
                    childLeftOffsetFromContainingBlock,
                    childTopOffsetFromContainingBlock,
                    containingNodeAvailableInnerWidth,
                    containingNodeAvailableInnerHeight);
            }
        }
    }
}
