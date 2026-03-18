// Port of yoga/algorithm/CalculateLayout.cpp — helper functions
// constrainMaxSizeForMode, computeFlexBasisForChild, measureNodeWithMeasureFunc, etc.

namespace Asura.Layout.Core.Algorithm;

using System;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Numeric;
using Asura.Layout.Core.Style;

internal static partial class LayoutAlgorithm
{
    private static void ConstrainMaxSizeForMode(
        Node node, Direction direction, FlexDirection axis,
        float ownerAxisSize, float ownerWidth,
        ref SizingMode mode, ref float size)
    {
        var maxSize = node.Style.ResolvedMaxDimension(
            direction, FlexDirectionUtils.Dimension(axis), ownerAxisSize, ownerWidth);
        var margin = new FloatOptional(node.Style.ComputeMarginForAxis(axis, ownerWidth));
        var maxSizeWithMargin = maxSize + margin;

        switch (mode)
        {
            case SizingMode.StretchFit:
            case SizingMode.FitContent:
                if (maxSizeWithMargin.IsDefined && size > maxSizeWithMargin.Unwrap())
                    size = maxSizeWithMargin.Unwrap();
                break;
            case SizingMode.MaxContent:
                if (maxSizeWithMargin.IsDefined)
                {
                    mode = SizingMode.FitContent;
                    size = maxSizeWithMargin.Unwrap();
                }
                break;
        }
    }

    private static void ComputeFlexBasisForChild(
        Node node, Node child,
        float width, SizingMode widthMode,
        float height,
        float ownerWidth, float ownerHeight,
        SizingMode heightMode,
        Direction direction,
        ref LayoutData layoutMarkerData,
        uint depth, uint generationCount)
    {
        var mainAxis = FlexDirectionUtils.ResolveDirection(node.Style.FlexDirection, direction);
        bool isMainAxisRow = FlexDirectionUtils.IsRow(mainAxis);
        float mainAxisSize = isMainAxisRow ? width : height;
        float mainAxisOwnerSize = isMainAxisRow ? ownerWidth : ownerHeight;

        float childWidth = float.NaN;
        float childHeight = float.NaN;
        SizingMode childWidthSizingMode;
        SizingMode childHeightSizingMode;

        var resolvedFlexBasis = child.ResolveFlexBasis(direction, mainAxis, mainAxisOwnerSize, ownerWidth);
        bool isRowStyleDimDefined = child.HasDefiniteLength(Dimension.Width, ownerWidth);
        bool isColumnStyleDimDefined = child.HasDefiniteLength(Dimension.Height, ownerHeight);

        bool fixFlexBasisFitContent = node.Config.IsExperimentalFeatureEnabled(ExperimentalFeature.FixFlexBasisFitContent);

        bool useResolvedFlexBasis = resolvedFlexBasis.IsDefined && Comparison.IsDefined(mainAxisSize);
        if (fixFlexBasisFitContent && resolvedFlexBasis.IsDefined && resolvedFlexBasis.Unwrap() > 0)
            useResolvedFlexBasis = true;

        if (useResolvedFlexBasis)
        {
            if (child.Layout.ComputedFlexBasis.IsUndefined ||
                (child.Config.IsExperimentalFeatureEnabled(ExperimentalFeature.WebFlexBasis) &&
                 child.Layout.ComputedFlexBasisGeneration != generationCount))
            {
                var paddingAndBorder = new FloatOptional(
                    BoundAxisUtils.PaddingAndBorderForAxis(child, mainAxis, direction, ownerWidth));
                child.SetLayoutComputedFlexBasis(
                    MaxOrDefined(resolvedFlexBasis, paddingAndBorder));
            }
        }
        else if (isMainAxisRow && isRowStyleDimDefined)
        {
            var paddingAndBorder = new FloatOptional(
                BoundAxisUtils.PaddingAndBorderForAxis(child, FlexDirection.Row, direction, ownerWidth));
            child.SetLayoutComputedFlexBasis(
                MaxOrDefined(
                    child.GetResolvedDimension(direction, Dimension.Width, ownerWidth, ownerWidth),
                    paddingAndBorder));
        }
        else if (!isMainAxisRow && isColumnStyleDimDefined)
        {
            var paddingAndBorder = new FloatOptional(
                BoundAxisUtils.PaddingAndBorderForAxis(child, FlexDirection.Column, direction, ownerWidth));
            child.SetLayoutComputedFlexBasis(
                MaxOrDefined(
                    child.GetResolvedDimension(direction, Dimension.Height, ownerHeight, ownerWidth),
                    paddingAndBorder));
        }
        else
        {
            // Need to measure the child
            childWidthSizingMode = SizingMode.MaxContent;
            childHeightSizingMode = SizingMode.MaxContent;

            float marginRow = child.Style.ComputeMarginForAxis(FlexDirection.Row, ownerWidth);
            float marginColumn = child.Style.ComputeMarginForAxis(FlexDirection.Column, ownerWidth);

            if (isRowStyleDimDefined)
            {
                childWidth = child.GetResolvedDimension(direction, Dimension.Width, ownerWidth, ownerWidth).Unwrap() + marginRow;
                childWidthSizingMode = SizingMode.StretchFit;
            }
            if (isColumnStyleDimDefined)
            {
                childHeight = child.GetResolvedDimension(direction, Dimension.Height, ownerHeight, ownerWidth).Unwrap() + marginColumn;
                childHeightSizingMode = SizingMode.StretchFit;
            }

            // The W3C spec doesn't say anything about the 'overflow' property
            if ((!isMainAxisRow && node.Style.Overflow == Overflow.Scroll) ||
                node.Style.Overflow != Overflow.Scroll)
            {
                if (Comparison.IsUndefined(childWidth) && Comparison.IsDefined(width))
                {
                    childWidth = width;
                    childWidthSizingMode = SizingMode.FitContent;
                }
            }

            bool applyHeightFitContent = isMainAxisRow || node.Style.Overflow != Overflow.Scroll;
            if (fixFlexBasisFitContent)
            {
                applyHeightFitContent = isMainAxisRow ||
                    (child.HasMeasureFunc && node.Style.Overflow != Overflow.Scroll);
            }
            if (applyHeightFitContent && Comparison.IsUndefined(childHeight) && Comparison.IsDefined(height))
            {
                childHeight = height;
                childHeightSizingMode = SizingMode.FitContent;
            }

            var childStyle = child.Style;
            if (childStyle.AspectRatio.IsDefined)
            {
                if (!isMainAxisRow && childWidthSizingMode == SizingMode.StretchFit)
                {
                    childHeight = marginColumn + (childWidth - marginRow) / childStyle.AspectRatio.Unwrap();
                    childHeightSizingMode = SizingMode.StretchFit;
                }
                else if (isMainAxisRow && childHeightSizingMode == SizingMode.StretchFit)
                {
                    childWidth = marginRow + (childHeight - marginColumn) * childStyle.AspectRatio.Unwrap();
                    childWidthSizingMode = SizingMode.StretchFit;
                }
            }

            // Cross-axis stretch
            bool hasExactWidth = Comparison.IsDefined(width) && widthMode == SizingMode.StretchFit;
            bool childWidthStretch = AlignUtils.ResolveChildAlignment(node, child) == Align.Stretch &&
                                     childWidthSizingMode != SizingMode.StretchFit;
            if (!isMainAxisRow && !isRowStyleDimDefined && hasExactWidth && childWidthStretch)
            {
                childWidth = width;
                childWidthSizingMode = SizingMode.StretchFit;
                if (childStyle.AspectRatio.IsDefined)
                {
                    childHeight = (childWidth - marginRow) / childStyle.AspectRatio.Unwrap();
                    childHeightSizingMode = SizingMode.StretchFit;
                }
            }

            bool hasExactHeight = Comparison.IsDefined(height) && heightMode == SizingMode.StretchFit;
            bool childHeightStretch = AlignUtils.ResolveChildAlignment(node, child) == Align.Stretch &&
                                      childHeightSizingMode != SizingMode.StretchFit;
            if (isMainAxisRow && !isColumnStyleDimDefined && hasExactHeight && childHeightStretch)
            {
                childHeight = height;
                childHeightSizingMode = SizingMode.StretchFit;
                if (childStyle.AspectRatio.IsDefined)
                {
                    childWidth = (childHeight - marginColumn) * childStyle.AspectRatio.Unwrap();
                    childWidthSizingMode = SizingMode.StretchFit;
                }
            }

            ConstrainMaxSizeForMode(child, direction, FlexDirection.Row, ownerWidth, ownerWidth,
                ref childWidthSizingMode, ref childWidth);
            ConstrainMaxSizeForMode(child, direction, FlexDirection.Column, ownerHeight, ownerWidth,
                ref childHeightSizingMode, ref childHeight);

            // Measure the child
            CalculateLayoutInternal(
                child, childWidth, childHeight, direction,
                childWidthSizingMode, childHeightSizingMode,
                ownerWidth, ownerHeight,
                false, LayoutPassReason.MeasureChild,
                ref layoutMarkerData, depth, generationCount);

            child.SetLayoutComputedFlexBasis(new FloatOptional(
                Comparison.MaxOrDefined(
                    child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(mainAxis)),
                    BoundAxisUtils.PaddingAndBorderForAxis(child, mainAxis, direction, ownerWidth))));
        }

        child.SetLayoutComputedFlexBasisGeneration(generationCount);
    }

    private static void MeasureNodeWithMeasureFunc(
        Node node, Direction direction,
        float availableWidth, float availableHeight,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight,
        ref LayoutData layoutMarkerData, LayoutPassReason reason)
    {
        if (widthSizingMode == SizingMode.MaxContent)
            availableWidth = float.NaN;
        if (heightSizingMode == SizingMode.MaxContent)
            availableHeight = float.NaN;

        var layout = node.Layout;
        float paddingAndBorderAxisRow = layout.GetPadding(PhysicalEdge.Left) +
            layout.GetPadding(PhysicalEdge.Right) + layout.GetBorder(PhysicalEdge.Left) +
            layout.GetBorder(PhysicalEdge.Right);
        float paddingAndBorderAxisColumn = layout.GetPadding(PhysicalEdge.Top) +
            layout.GetPadding(PhysicalEdge.Bottom) + layout.GetBorder(PhysicalEdge.Top) +
            layout.GetBorder(PhysicalEdge.Bottom);

        float innerWidth = Comparison.IsUndefined(availableWidth)
            ? availableWidth
            : Comparison.MaxOrDefined(0f, availableWidth - paddingAndBorderAxisRow);
        float innerHeight = Comparison.IsUndefined(availableHeight)
            ? availableHeight
            : Comparison.MaxOrDefined(0f, availableHeight - paddingAndBorderAxisColumn);

        if (widthSizingMode == SizingMode.StretchFit && heightSizingMode == SizingMode.StretchFit)
        {
            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, FlexDirection.Row, direction, availableWidth, ownerWidth, ownerWidth),
                Dimension.Width);
            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, FlexDirection.Column, direction, availableHeight, ownerHeight, ownerWidth),
                Dimension.Height);
        }
        else
        {
            var measuredSize = node.Measure(
                innerWidth, AlignUtils.ToMeasureMode(widthSizingMode),
                innerHeight, AlignUtils.ToMeasureMode(heightSizingMode));

            layoutMarkerData.MeasureCallbacks++;

            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, FlexDirection.Row, direction,
                    (widthSizingMode == SizingMode.MaxContent || widthSizingMode == SizingMode.FitContent)
                        ? measuredSize.Width + paddingAndBorderAxisRow
                        : availableWidth,
                    ownerWidth, ownerWidth),
                Dimension.Width);

            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, FlexDirection.Column, direction,
                    (heightSizingMode == SizingMode.MaxContent || heightSizingMode == SizingMode.FitContent)
                        ? measuredSize.Height + paddingAndBorderAxisColumn
                        : availableHeight,
                    ownerHeight, ownerWidth),
                Dimension.Height);
        }
    }

    private static void MeasureNodeWithoutChildren(
        Node node, Direction direction,
        float availableWidth, float availableHeight,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight)
    {
        var layout = node.Layout;
        float w = availableWidth;
        if (widthSizingMode == SizingMode.MaxContent || widthSizingMode == SizingMode.FitContent)
        {
            w = layout.GetPadding(PhysicalEdge.Left) + layout.GetPadding(PhysicalEdge.Right) +
                layout.GetBorder(PhysicalEdge.Left) + layout.GetBorder(PhysicalEdge.Right);
        }
        node.SetLayoutMeasuredDimension(
            BoundAxisUtils.BoundAxis(node, FlexDirection.Row, direction, w, ownerWidth, ownerWidth),
            Dimension.Width);

        float h = availableHeight;
        if (heightSizingMode == SizingMode.MaxContent || heightSizingMode == SizingMode.FitContent)
        {
            h = layout.GetPadding(PhysicalEdge.Top) + layout.GetPadding(PhysicalEdge.Bottom) +
                layout.GetBorder(PhysicalEdge.Top) + layout.GetBorder(PhysicalEdge.Bottom);
        }
        node.SetLayoutMeasuredDimension(
            BoundAxisUtils.BoundAxis(node, FlexDirection.Column, direction, h, ownerHeight, ownerWidth),
            Dimension.Height);
    }

    private static bool IsFixedSize(float dim, SizingMode sizingMode)
    {
        return sizingMode == SizingMode.StretchFit ||
               (Comparison.IsDefined(dim) && sizingMode == SizingMode.FitContent && dim <= 0f);
    }

    private static bool MeasureNodeWithFixedSize(
        Node node, Direction direction,
        float availableWidth, float availableHeight,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight)
    {
        if (IsFixedSize(availableWidth, widthSizingMode) &&
            IsFixedSize(availableHeight, heightSizingMode))
        {
            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, FlexDirection.Row, direction,
                    Comparison.IsUndefined(availableWidth) || (widthSizingMode == SizingMode.FitContent && availableWidth < 0f)
                        ? 0f : availableWidth,
                    ownerWidth, ownerWidth),
                Dimension.Width);

            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, FlexDirection.Column, direction,
                    Comparison.IsUndefined(availableHeight) || (heightSizingMode == SizingMode.FitContent && availableHeight < 0f)
                        ? 0f : availableHeight,
                    ownerHeight, ownerWidth),
                Dimension.Height);
            return true;
        }
        return false;
    }

    private static void ZeroOutLayoutRecursively(Node node)
    {
        node.Layout.SetDimension(Dimension.Width, 0);
        node.Layout.SetDimension(Dimension.Height, 0);
        node.SetHasNewLayout(true);

        for (int i = 0; i < node.GetDirectChildCount(); i++)
        {
            ZeroOutLayoutRecursively(node.GetChild(i));
        }
    }

    private static void CleanupContentsNodesRecursively(Node node)
    {
        if (!node.HasContentsChildren) return;
        for (int i = 0; i < node.GetDirectChildCount(); i++)
        {
            var child = node.GetChild(i);
            if (child.Style.Display == Display.Contents)
            {
                // Reset layout to zero state (matching C++ getLayout() = {})
                child.Layout.SetPosition(PhysicalEdge.Left, 0);
                child.Layout.SetPosition(PhysicalEdge.Top, 0);
                child.Layout.SetPosition(PhysicalEdge.Right, 0);
                child.Layout.SetPosition(PhysicalEdge.Bottom, 0);
                child.Layout.SetMargin(PhysicalEdge.Left, 0);
                child.Layout.SetMargin(PhysicalEdge.Top, 0);
                child.Layout.SetMargin(PhysicalEdge.Right, 0);
                child.Layout.SetMargin(PhysicalEdge.Bottom, 0);
                child.Layout.SetBorder(PhysicalEdge.Left, 0);
                child.Layout.SetBorder(PhysicalEdge.Top, 0);
                child.Layout.SetBorder(PhysicalEdge.Right, 0);
                child.Layout.SetBorder(PhysicalEdge.Bottom, 0);
                child.Layout.SetPadding(PhysicalEdge.Left, 0);
                child.Layout.SetPadding(PhysicalEdge.Top, 0);
                child.Layout.SetPadding(PhysicalEdge.Right, 0);
                child.Layout.SetPadding(PhysicalEdge.Bottom, 0);
                child.Layout.SetDimension(Dimension.Width, 0);
                child.Layout.SetDimension(Dimension.Height, 0);
                child.Layout.SetMeasuredDimension(Dimension.Width, 0);
                child.Layout.SetMeasuredDimension(Dimension.Height, 0);
                child.SetHasNewLayout(true);
                child.SetDirty(false);
                CleanupContentsNodesRecursively(child);
            }
        }
    }

    private static float CalculateAvailableInnerDimension(
        Node node, Direction direction, Dimension dimension,
        float availableDim, float paddingAndBorder,
        float ownerDim, float ownerWidth)
    {
        float availableInnerDim = availableDim - paddingAndBorder;
        if (Comparison.IsDefined(availableInnerDim))
        {
            var minDimensionOptional = node.Style.ResolvedMinDimension(
                direction, dimension, ownerDim, ownerWidth);
            float minInnerDim = minDimensionOptional.IsUndefined
                ? 0f : minDimensionOptional.Unwrap() - paddingAndBorder;

            var maxDimensionOptional = node.Style.ResolvedMaxDimension(
                direction, dimension, ownerDim, ownerWidth);
            float maxInnerDim = maxDimensionOptional.IsUndefined
                ? float.MaxValue : maxDimensionOptional.Unwrap() - paddingAndBorder;

            availableInnerDim = Comparison.MaxOrDefined(
                Comparison.MinOrDefined(availableInnerDim, maxInnerDim), minInnerDim);
        }
        return availableInnerDim;
    }

    private static float ComputeFlexBasisForChildren(
        Node node,
        float availableInnerWidth, float availableInnerHeight,
        float ownerWidth, float ownerHeight,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        Direction direction, FlexDirection mainAxis,
        bool performLayout,
        ref LayoutData layoutMarkerData,
        uint depth, uint generationCount)
    {
        float totalOuterFlexBasis = 0f;
        Node? singleFlexChild = null;
        bool isMainAxisRow = FlexDirectionUtils.IsRow(mainAxis);
        SizingMode sizingModeMainDim = isMainAxisRow ? widthSizingMode : heightSizingMode;

        if (sizingModeMainDim == SizingMode.StretchFit)
        {
            foreach (var child in node.GetLayoutableChildren())
            {
                if (child.IsNodeFlexible())
                {
                    if (singleFlexChild != null ||
                        Comparison.InexactEquals(child.ResolveFlexGrow(), 0f) ||
                        Comparison.InexactEquals(child.ResolveFlexShrink(), 0f))
                    {
                        singleFlexChild = null;
                        break;
                    }
                    else
                    {
                        singleFlexChild = child;
                    }
                }
            }
        }

        foreach (var child in node.GetLayoutableChildren())
        {
            child.ProcessDimensions();
            if (child.Style.Display == Display.None)
            {
                ZeroOutLayoutRecursively(child);
                child.SetHasNewLayout(true);
                child.SetDirty(false);
                continue;
            }
            if (performLayout)
            {
                var childDirection = child.ResolveDirection(direction);
                child.SetPosition(childDirection, availableInnerWidth, availableInnerHeight);
            }

            if (child.Style.PositionType == PositionType.Absolute)
                continue;

            if (child == singleFlexChild)
            {
                child.SetLayoutComputedFlexBasisGeneration(generationCount);
                child.SetLayoutComputedFlexBasis(new FloatOptional(0));
            }
            else
            {
                ComputeFlexBasisForChild(
                    node, child,
                    availableInnerWidth, widthSizingMode,
                    availableInnerHeight,
                    ownerWidth, ownerHeight,
                    heightSizingMode, direction,
                    ref layoutMarkerData, depth, generationCount);
            }

            totalOuterFlexBasis +=
                child.Layout.ComputedFlexBasis.UnwrapOr(0f) +
                child.Style.ComputeMarginForAxis(mainAxis, availableInnerWidth);
        }

        return totalOuterFlexBasis;
    }

    private static float DistributeFreeSpaceSecondPass(
        ref FlexLine flexLine, Node node,
        FlexDirection mainAxis, FlexDirection crossAxis,
        Direction direction, float ownerWidth,
        float mainAxisOwnerSize, float availableInnerMainDim,
        float availableInnerCrossDim, float availableInnerWidth,
        float availableInnerHeight, bool mainAxisOverflows,
        SizingMode sizingModeCrossDim, bool performLayout,
        ref LayoutData layoutMarkerData, uint depth, uint generationCount)
    {
        float deltaFreeSpace = 0;
        bool isMainAxisRow = FlexDirectionUtils.IsRow(mainAxis);
        bool isNodeFlexWrap = node.Style.FlexWrap != Wrap.NoWrap;

        foreach (var currentLineChild in flexLine.ItemsInFlow)
        {
            float childFlexBasis = BoundAxisUtils.BoundAxisWithinMinAndMax(
                currentLineChild, direction, mainAxis,
                currentLineChild.Layout.ComputedFlexBasis,
                mainAxisOwnerSize, ownerWidth).UnwrapOr(0f);
            float updatedMainSize = childFlexBasis;

            if (Comparison.IsDefined(flexLine.Layout.RemainingFreeSpace) &&
                flexLine.Layout.RemainingFreeSpace < 0)
            {
                float flexShrinkScaledFactor = -currentLineChild.ResolveFlexShrink() * childFlexBasis;
                if (flexShrinkScaledFactor != 0)
                {
                    float childSize;
                    if (Comparison.IsDefined(flexLine.Layout.TotalFlexShrinkScaledFactors) &&
                        flexLine.Layout.TotalFlexShrinkScaledFactors == 0)
                    {
                        childSize = childFlexBasis + flexShrinkScaledFactor;
                    }
                    else
                    {
                        childSize = childFlexBasis +
                            (flexLine.Layout.RemainingFreeSpace / flexLine.Layout.TotalFlexShrinkScaledFactors) *
                            flexShrinkScaledFactor;
                    }
                    updatedMainSize = BoundAxisUtils.BoundAxis(
                        currentLineChild, mainAxis, direction,
                        childSize, availableInnerMainDim, availableInnerWidth);
                }
            }
            else if (Comparison.IsDefined(flexLine.Layout.RemainingFreeSpace) &&
                     flexLine.Layout.RemainingFreeSpace > 0)
            {
                float flexGrowFactor = currentLineChild.ResolveFlexGrow();
                if (!float.IsNaN(flexGrowFactor) && flexGrowFactor != 0)
                {
                    updatedMainSize = BoundAxisUtils.BoundAxis(
                        currentLineChild, mainAxis, direction,
                        childFlexBasis + flexLine.Layout.RemainingFreeSpace /
                            flexLine.Layout.TotalFlexGrowFactors * flexGrowFactor,
                        availableInnerMainDim, availableInnerWidth);
                }
            }

            deltaFreeSpace += updatedMainSize - childFlexBasis;

            float marginMain = currentLineChild.Style.ComputeMarginForAxis(mainAxis, availableInnerWidth);
            float marginCross = currentLineChild.Style.ComputeMarginForAxis(crossAxis, availableInnerWidth);

            float childCrossSize = float.NaN;
            float childMainSize = updatedMainSize + marginMain;
            SizingMode childCrossSizingMode;
            SizingMode childMainSizingMode = SizingMode.StretchFit;

            var childStyle = currentLineChild.Style;
            if (childStyle.AspectRatio.IsDefined)
            {
                childCrossSize = isMainAxisRow
                    ? (childMainSize - marginMain) / childStyle.AspectRatio.Unwrap()
                    : (childMainSize - marginMain) * childStyle.AspectRatio.Unwrap();
                childCrossSizingMode = SizingMode.StretchFit;
                childCrossSize += marginCross;
            }
            else if (
                !float.IsNaN(availableInnerCrossDim) &&
                !currentLineChild.HasDefiniteLength(FlexDirectionUtils.Dimension(crossAxis), availableInnerCrossDim) &&
                sizingModeCrossDim == SizingMode.StretchFit &&
                !(isNodeFlexWrap && mainAxisOverflows) &&
                AlignUtils.ResolveChildAlignment(node, currentLineChild) == Align.Stretch &&
                !currentLineChild.Style.FlexStartMarginIsAuto(crossAxis, direction) &&
                !currentLineChild.Style.FlexEndMarginIsAuto(crossAxis, direction))
            {
                childCrossSize = availableInnerCrossDim;
                childCrossSizingMode = SizingMode.StretchFit;
            }
            else if (!currentLineChild.HasDefiniteLength(FlexDirectionUtils.Dimension(crossAxis), availableInnerCrossDim))
            {
                childCrossSize = availableInnerCrossDim;
                childCrossSizingMode = Comparison.IsUndefined(childCrossSize)
                    ? SizingMode.MaxContent : SizingMode.FitContent;
            }
            else
            {
                childCrossSize = currentLineChild.GetResolvedDimension(
                    direction, FlexDirectionUtils.Dimension(crossAxis),
                    availableInnerCrossDim, availableInnerWidth).UnwrapOr(float.NaN) + marginCross;
                bool isLoosePercentageMeasurement =
                    currentLineChild.GetProcessedDimension(FlexDirectionUtils.Dimension(crossAxis)).IsPercent &&
                    sizingModeCrossDim != SizingMode.StretchFit;
                childCrossSizingMode = Comparison.IsUndefined(childCrossSize) || isLoosePercentageMeasurement
                    ? SizingMode.MaxContent : SizingMode.StretchFit;
            }

            ConstrainMaxSizeForMode(currentLineChild, direction, mainAxis, availableInnerMainDim,
                availableInnerWidth, ref childMainSizingMode, ref childMainSize);
            ConstrainMaxSizeForMode(currentLineChild, direction, crossAxis, availableInnerCrossDim,
                availableInnerWidth, ref childCrossSizingMode, ref childCrossSize);

            bool requiresStretchLayout =
                !currentLineChild.HasDefiniteLength(FlexDirectionUtils.Dimension(crossAxis), availableInnerCrossDim) &&
                AlignUtils.ResolveChildAlignment(node, currentLineChild) == Align.Stretch &&
                !currentLineChild.Style.FlexStartMarginIsAuto(crossAxis, direction) &&
                !currentLineChild.Style.FlexEndMarginIsAuto(crossAxis, direction);

            float childW = isMainAxisRow ? childMainSize : childCrossSize;
            float childH = !isMainAxisRow ? childMainSize : childCrossSize;
            SizingMode childWidthSizingMode = isMainAxisRow ? childMainSizingMode : childCrossSizingMode;
            SizingMode childHeightSizingMode = !isMainAxisRow ? childMainSizingMode : childCrossSizingMode;

            bool isLayoutPass = performLayout && !requiresStretchLayout;

            CalculateLayoutInternal(
                currentLineChild, childW, childH,
                node.Layout.Direction,
                childWidthSizingMode, childHeightSizingMode,
                availableInnerWidth, availableInnerHeight,
                isLayoutPass,
                isLayoutPass ? LayoutPassReason.FlexLayout : LayoutPassReason.FlexMeasure,
                ref layoutMarkerData, depth, generationCount);

            node.SetLayoutHadOverflow(node.Layout.HadOverflow || currentLineChild.Layout.HadOverflow);
        }

        return deltaFreeSpace;
    }

    private static void DistributeFreeSpaceFirstPass(
        ref FlexLine flexLine, Direction direction,
        FlexDirection mainAxis, float ownerWidth,
        float mainAxisOwnerSize, float availableInnerMainDim,
        float availableInnerWidth)
    {
        float deltaFreeSpace = 0;
        var layout = flexLine.Layout;

        foreach (var currentLineChild in flexLine.ItemsInFlow)
        {
            float childFlexBasis = BoundAxisUtils.BoundAxisWithinMinAndMax(
                currentLineChild, direction, mainAxis,
                currentLineChild.Layout.ComputedFlexBasis,
                mainAxisOwnerSize, ownerWidth).UnwrapOr(0f);

            if (layout.RemainingFreeSpace < 0)
            {
                float flexShrinkScaledFactor = -currentLineChild.ResolveFlexShrink() * childFlexBasis;

                if (Comparison.IsDefined(flexShrinkScaledFactor) && flexShrinkScaledFactor != 0)
                {
                    float baseMainSize = childFlexBasis +
                        layout.RemainingFreeSpace / layout.TotalFlexShrinkScaledFactors * flexShrinkScaledFactor;
                    float boundMainSize = BoundAxisUtils.BoundAxis(
                        currentLineChild, mainAxis, direction,
                        baseMainSize, availableInnerMainDim, availableInnerWidth);

                    if (Comparison.IsDefined(baseMainSize) && Comparison.IsDefined(boundMainSize) &&
                        baseMainSize != boundMainSize)
                    {
                        deltaFreeSpace += boundMainSize - childFlexBasis;
                        layout.TotalFlexShrinkScaledFactors -=
                            (-currentLineChild.ResolveFlexShrink() *
                             currentLineChild.Layout.ComputedFlexBasis.Unwrap());
                    }
                }
            }
            else if (Comparison.IsDefined(layout.RemainingFreeSpace) &&
                     layout.RemainingFreeSpace > 0)
            {
                float flexGrowFactor = currentLineChild.ResolveFlexGrow();
                if (Comparison.IsDefined(flexGrowFactor) && flexGrowFactor != 0)
                {
                    float baseMainSize = childFlexBasis +
                        layout.RemainingFreeSpace / layout.TotalFlexGrowFactors * flexGrowFactor;
                    float boundMainSize = BoundAxisUtils.BoundAxis(
                        currentLineChild, mainAxis, direction,
                        baseMainSize, availableInnerMainDim, availableInnerWidth);

                    if (Comparison.IsDefined(baseMainSize) && Comparison.IsDefined(boundMainSize) &&
                        baseMainSize != boundMainSize)
                    {
                        deltaFreeSpace += boundMainSize - childFlexBasis;
                        layout.TotalFlexGrowFactors -= flexGrowFactor;
                    }
                }
            }
        }

        layout.RemainingFreeSpace -= deltaFreeSpace;
        flexLine.Layout = layout;
    }

    private static void ResolveFlexibleLength(
        Node node, ref FlexLine flexLine,
        FlexDirection mainAxis, FlexDirection crossAxis,
        Direction direction, float ownerWidth,
        float mainAxisOwnerSize,
        float availableInnerMainDim, float availableInnerCrossDim,
        float availableInnerWidth, float availableInnerHeight,
        bool mainAxisOverflows, SizingMode sizingModeCrossDim,
        bool performLayout,
        ref LayoutData layoutMarkerData, uint depth, uint generationCount)
    {
        float originalFreeSpace = flexLine.Layout.RemainingFreeSpace;

        DistributeFreeSpaceFirstPass(
            ref flexLine, direction, mainAxis, ownerWidth,
            mainAxisOwnerSize, availableInnerMainDim, availableInnerWidth);

        float distributedFreeSpace = DistributeFreeSpaceSecondPass(
            ref flexLine, node, mainAxis, crossAxis, direction,
            ownerWidth, mainAxisOwnerSize,
            availableInnerMainDim, availableInnerCrossDim,
            availableInnerWidth, availableInnerHeight,
            mainAxisOverflows, sizingModeCrossDim, performLayout,
            ref layoutMarkerData, depth, generationCount);

        var layout = flexLine.Layout;
        layout.RemainingFreeSpace = originalFreeSpace - distributedFreeSpace;
        flexLine.Layout = layout;
    }

    private static void JustifyMainAxis(
        Node node, ref FlexLine flexLine,
        FlexDirection mainAxis, FlexDirection crossAxis,
        Direction direction,
        SizingMode sizingModeMainDim, SizingMode sizingModeCrossDim,
        float mainAxisOwnerSize, float ownerWidth,
        float availableInnerMainDim, float availableInnerCrossDim,
        float availableInnerWidth, bool performLayout)
    {
        var style = node.Style;
        float leadingPaddingAndBorderMain = style.ComputeFlexStartPaddingAndBorder(mainAxis, direction, ownerWidth);
        float trailingPaddingAndBorderMain = style.ComputeFlexEndPaddingAndBorder(mainAxis, direction, ownerWidth);
        float gap = style.ComputeGapForAxis(mainAxis, availableInnerMainDim);

        var layout = flexLine.Layout;

        if (sizingModeMainDim == SizingMode.FitContent && layout.RemainingFreeSpace > 0)
        {
            if (style.GetMinDimension(FlexDirectionUtils.Dimension(mainAxis)).IsDefined &&
                style.ResolvedMinDimension(direction, FlexDirectionUtils.Dimension(mainAxis), mainAxisOwnerSize, ownerWidth).IsDefined)
            {
                float minAvailableMainDim =
                    style.ResolvedMinDimension(direction, FlexDirectionUtils.Dimension(mainAxis), mainAxisOwnerSize, ownerWidth).Unwrap() -
                    leadingPaddingAndBorderMain - trailingPaddingAndBorderMain;
                float occupiedSpaceByChildNodes = availableInnerMainDim - layout.RemainingFreeSpace;
                layout.RemainingFreeSpace = Comparison.MaxOrDefined(0f, minAvailableMainDim - occupiedSpaceByChildNodes);
            }
            else
            {
                layout.RemainingFreeSpace = 0;
            }
        }

        float leadingMainDim = 0;
        float betweenMainDim = gap;
        Justify justifyContent = layout.RemainingFreeSpace >= 0
            ? style.JustifyContent
            : AlignUtils.FallbackAlignment(style.JustifyContent);

        if (flexLine.NumberOfAutoMargins == 0)
        {
            switch (justifyContent)
            {
                case Justify.Center:
                    leadingMainDim = layout.RemainingFreeSpace / 2;
                    break;
                case Justify.FlexEnd:
                    leadingMainDim = layout.RemainingFreeSpace;
                    break;
                case Justify.SpaceBetween:
                    if (flexLine.ItemsInFlow.Count > 1)
                        betweenMainDim += layout.RemainingFreeSpace / (float)(flexLine.ItemsInFlow.Count - 1);
                    break;
                case Justify.SpaceEvenly:
                    leadingMainDim = layout.RemainingFreeSpace / (float)(flexLine.ItemsInFlow.Count + 1);
                    betweenMainDim += leadingMainDim;
                    break;
                case Justify.SpaceAround:
                    leadingMainDim = 0.5f * layout.RemainingFreeSpace / (float)flexLine.ItemsInFlow.Count;
                    betweenMainDim += leadingMainDim * 2;
                    break;
            }
        }

        layout.MainDim = leadingPaddingAndBorderMain + leadingMainDim;
        layout.CrossDim = 0;

        float maxAscentForCurrentLine = 0;
        float maxDescentForCurrentLine = 0;
        bool isNodeBaselineLayout = BaselineUtils.IsBaselineLayout(node);
        bool isMainAxisRow = FlexDirectionUtils.IsRow(mainAxis);

        for (int idx = 0; idx < flexLine.ItemsInFlow.Count; idx++)
        {
            var child = flexLine.ItemsInFlow[idx];
            var childLayout = child.Layout;

            if (child.Style.FlexStartMarginIsAuto(mainAxis, direction) &&
                layout.RemainingFreeSpace > 0f)
            {
                layout.MainDim += layout.RemainingFreeSpace / (float)flexLine.NumberOfAutoMargins;
            }

            if (performLayout)
            {
                child.SetLayoutPosition(
                    childLayout.GetPosition(FlexDirectionUtils.FlexStartPhysicalEdge(mainAxis)) + layout.MainDim,
                    FlexDirectionUtils.FlexStartPhysicalEdge(mainAxis));
            }

            if (idx != flexLine.ItemsInFlow.Count - 1)
                layout.MainDim += betweenMainDim;

            if (child.Style.FlexEndMarginIsAuto(mainAxis, direction) &&
                layout.RemainingFreeSpace > 0f)
            {
                layout.MainDim += layout.RemainingFreeSpace / (float)flexLine.NumberOfAutoMargins;
            }

            bool canSkipFlex = !performLayout && sizingModeCrossDim == SizingMode.StretchFit;
            if (canSkipFlex)
            {
                layout.MainDim +=
                    child.Style.ComputeMarginForAxis(mainAxis, availableInnerWidth) +
                    childLayout.ComputedFlexBasis.UnwrapOr(0f);
                layout.CrossDim = availableInnerCrossDim;
            }
            else
            {
                layout.MainDim += child.DimensionWithMargin(mainAxis, availableInnerWidth);

                if (isNodeBaselineLayout)
                {
                    float ascent = BaselineUtils.CalculateBaseline(child) +
                        child.Style.ComputeFlexStartMarginFloat(FlexDirection.Column, direction, availableInnerWidth);
                    float descent = child.Layout.GetMeasuredDimension(Dimension.Height) +
                        child.Style.ComputeMarginForAxis(FlexDirection.Column, availableInnerWidth) - ascent;
                    maxAscentForCurrentLine = Comparison.MaxOrDefined(maxAscentForCurrentLine, ascent);
                    maxDescentForCurrentLine = Comparison.MaxOrDefined(maxDescentForCurrentLine, descent);
                }
                else
                {
                    layout.CrossDim = Comparison.MaxOrDefined(
                        layout.CrossDim,
                        child.DimensionWithMargin(crossAxis, availableInnerWidth));
                }
            }
        }

        layout.MainDim += trailingPaddingAndBorderMain;

        if (isNodeBaselineLayout)
        {
            layout.CrossDim = maxAscentForCurrentLine + maxDescentForCurrentLine;
        }

        flexLine.Layout = layout;
    }

    private static FloatOptional MaxOrDefined(FloatOptional a, FloatOptional b)
    {
        if (a.IsDefined && b.IsDefined)
            return new FloatOptional(MathF.Max(a.Unwrap(), b.Unwrap()));
        return a.IsDefined ? a : b;
    }
}
