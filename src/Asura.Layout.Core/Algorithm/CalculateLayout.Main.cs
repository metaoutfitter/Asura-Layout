// Port of yoga/algorithm/CalculateLayout.cpp — calculateLayoutImpl
// This is the main layout algorithm implementation.

namespace Asura.Layout.Core.Algorithm;

using System;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Numeric;

internal static partial class LayoutAlgorithm
{
    private static void CalculateLayoutImpl(
        Node node,
        float availableWidth,
        float availableHeight,
        Direction ownerDirection,
        SizingMode widthSizingMode,
        SizingMode heightSizingMode,
        float ownerWidth,
        float ownerHeight,
        bool performLayout,
        LayoutPassReason reason,
        ref LayoutData layoutMarkerData,
        uint depth,
        uint generationCount)
    {
        if (performLayout) layoutMarkerData.Layouts++;
        else layoutMarkerData.Measures++;

        // Set the resolved direction
        Direction direction = node.ResolveDirection(ownerDirection);
        node.SetLayoutDirection(direction);

        var flexRowDirection = FlexDirectionUtils.ResolveDirection(FlexDirection.Row, direction);
        var flexColumnDirection = FlexDirectionUtils.ResolveDirection(FlexDirection.Column, direction);

        var startEdge = direction == Direction.LTR ? PhysicalEdge.Left : PhysicalEdge.Right;
        var endEdge = direction == Direction.LTR ? PhysicalEdge.Right : PhysicalEdge.Left;

        var style = node.Style;

        // Set margins
        float marginRowLeading = style.ComputeInlineStartMarginFloat(flexRowDirection, direction, ownerWidth);
        node.SetLayoutMargin(marginRowLeading, startEdge);
        float marginRowTrailing = style.ComputeInlineEndMarginFloat(flexRowDirection, direction, ownerWidth);
        node.SetLayoutMargin(marginRowTrailing, endEdge);
        float marginColumnLeading = style.ComputeInlineStartMarginFloat(flexColumnDirection, direction, ownerWidth);
        node.SetLayoutMargin(marginColumnLeading, PhysicalEdge.Top);
        float marginColumnTrailing = style.ComputeInlineEndMarginFloat(flexColumnDirection, direction, ownerWidth);
        node.SetLayoutMargin(marginColumnTrailing, PhysicalEdge.Bottom);

        float marginAxisRow = marginRowLeading + marginRowTrailing;
        float marginAxisColumn = marginColumnLeading + marginColumnTrailing;

        // Set borders
        node.SetLayoutBorder(style.ComputeInlineStartBorderFloat(flexRowDirection, direction), startEdge);
        node.SetLayoutBorder(style.ComputeInlineEndBorderFloat(flexRowDirection, direction), endEdge);
        node.SetLayoutBorder(style.ComputeInlineStartBorderFloat(flexColumnDirection, direction), PhysicalEdge.Top);
        node.SetLayoutBorder(style.ComputeInlineEndBorderFloat(flexColumnDirection, direction), PhysicalEdge.Bottom);

        // Set padding
        node.SetLayoutPadding(style.ComputeInlineStartPaddingFloat(flexRowDirection, direction, ownerWidth), startEdge);
        node.SetLayoutPadding(style.ComputeInlineEndPaddingFloat(flexRowDirection, direction, ownerWidth), endEdge);
        node.SetLayoutPadding(style.ComputeInlineStartPaddingFloat(flexColumnDirection, direction, ownerWidth), PhysicalEdge.Top);
        node.SetLayoutPadding(style.ComputeInlineEndPaddingFloat(flexColumnDirection, direction, ownerWidth), PhysicalEdge.Bottom);

        // Measure func nodes
        if (node.HasMeasureFunc)
        {
            MeasureNodeWithMeasureFunc(
                node, direction,
                availableWidth - marginAxisRow, availableHeight - marginAxisColumn,
                widthSizingMode, heightSizingMode,
                ownerWidth, ownerHeight,
                ref layoutMarkerData, reason);
            CleanupContentsNodesRecursively(node);
            return;
        }

        // No children
        int childCount = node.GetLayoutChildCount();
        if (childCount == 0)
        {
            MeasureNodeWithoutChildren(
                node, direction,
                availableWidth - marginAxisRow, availableHeight - marginAxisColumn,
                widthSizingMode, heightSizingMode,
                ownerWidth, ownerHeight);
            CleanupContentsNodesRecursively(node);
            return;
        }

        // Fixed size shortcut
        if (!performLayout && MeasureNodeWithFixedSize(
                node, direction,
                availableWidth - marginAxisRow, availableHeight - marginAxisColumn,
                widthSizingMode, heightSizingMode,
                ownerWidth, ownerHeight))
        {
            CleanupContentsNodesRecursively(node);
            return;
        }

        node.SetLayoutHadOverflow(false);
        CleanupContentsNodesRecursively(node);

        // STEP 1: CALCULATE VALUES FOR REMAINDER OF ALGORITHM
        FlexDirection mainAxis = FlexDirectionUtils.ResolveDirection(style.FlexDirection, direction);
        FlexDirection crossAxis = FlexDirectionUtils.ResolveCrossDirection(mainAxis, direction);
        bool isMainAxisRow = FlexDirectionUtils.IsRow(mainAxis);
        bool isNodeFlexWrap = style.FlexWrap != Wrap.NoWrap;

        float mainAxisOwnerSize = isMainAxisRow ? ownerWidth : ownerHeight;
        float crossAxisOwnerSize = isMainAxisRow ? ownerHeight : ownerWidth;

        float paddingAndBorderAxisMain = BoundAxisUtils.PaddingAndBorderForAxis(node, mainAxis, direction, ownerWidth);
        float paddingAndBorderAxisCross = BoundAxisUtils.PaddingAndBorderForAxis(node, crossAxis, direction, ownerWidth);
        float leadingPaddingAndBorderCross = style.ComputeFlexStartPaddingAndBorder(crossAxis, direction, ownerWidth);

        SizingMode sizingModeMainDim = isMainAxisRow ? widthSizingMode : heightSizingMode;
        SizingMode sizingModeCrossDim = isMainAxisRow ? heightSizingMode : widthSizingMode;

        float paddingAndBorderAxisRow = isMainAxisRow ? paddingAndBorderAxisMain : paddingAndBorderAxisCross;
        float paddingAndBorderAxisColumn = isMainAxisRow ? paddingAndBorderAxisCross : paddingAndBorderAxisMain;

        // STEP 2: DETERMINE AVAILABLE SIZE IN MAIN AND CROSS DIRECTIONS
        float availableInnerWidth = CalculateAvailableInnerDimension(
            node, direction, Dimension.Width,
            availableWidth - marginAxisRow, paddingAndBorderAxisRow,
            ownerWidth, ownerWidth);
        float availableInnerHeight = CalculateAvailableInnerDimension(
            node, direction, Dimension.Height,
            availableHeight - marginAxisColumn, paddingAndBorderAxisColumn,
            ownerHeight, ownerWidth);

        float availableInnerMainDim = isMainAxisRow ? availableInnerWidth : availableInnerHeight;
        float availableInnerCrossDim = isMainAxisRow ? availableInnerHeight : availableInnerWidth;

        // STEP 3: DETERMINE FLEX BASIS FOR EACH ITEM
        float ownerWidthForChildren = availableInnerWidth;
        float ownerHeightForChildren = availableInnerHeight;

        if (node.Config.IsExperimentalFeatureEnabled(ExperimentalFeature.FixFlexBasisFitContent))
        {
            var owner = node.Owner;
            bool isChildOfScrollContainer = owner != null && owner.Style.Overflow == Overflow.Scroll;
            if (!isChildOfScrollContainer)
            {
                if (Comparison.IsUndefined(ownerWidthForChildren) && Comparison.IsDefined(ownerWidth))
                {
                    ownerWidthForChildren = CalculateAvailableInnerDimension(
                        node, direction, Dimension.Width,
                        ownerWidth - marginAxisRow, paddingAndBorderAxisRow,
                        ownerWidth, ownerWidth);
                }
                if (Comparison.IsUndefined(ownerHeightForChildren) && Comparison.IsDefined(ownerHeight))
                {
                    ownerHeightForChildren = CalculateAvailableInnerDimension(
                        node, direction, Dimension.Height,
                        ownerHeight - marginAxisColumn, paddingAndBorderAxisColumn,
                        ownerHeight, ownerWidth);
                }
            }
        }

        float totalMainDim = ComputeFlexBasisForChildren(
            node, availableInnerWidth, availableInnerHeight,
            ownerWidthForChildren, ownerHeightForChildren,
            widthSizingMode, heightSizingMode,
            direction, mainAxis, performLayout,
            ref layoutMarkerData, depth, generationCount);

        if (childCount > 1)
        {
            totalMainDim += style.ComputeGapForAxis(mainAxis, availableInnerMainDim) * (float)(childCount - 1);
        }

        bool mainAxisOverflows = (sizingModeMainDim != SizingMode.MaxContent) &&
                                  totalMainDim > availableInnerMainDim;

        if (isNodeFlexWrap && mainAxisOverflows && sizingModeMainDim == SizingMode.FitContent)
        {
            sizingModeMainDim = SizingMode.StretchFit;
        }

        // STEP 4: COLLECT FLEX ITEMS INTO FLEX LINES
        int startOfLineIndex = 0;
        int lineCount = 0;
        float totalLineCrossDim = 0;
        float crossAxisGap = style.ComputeGapForAxis(crossAxis, availableInnerCrossDim);
        float maxLineMainDim = 0;

        while (true)
        {
            var flexLine = FlexLineCalculator.CalculateFlexLine(
                node, ownerDirection, ownerWidth,
                mainAxisOwnerSize, availableInnerWidth,
                availableInnerMainDim,
                ref startOfLineIndex, lineCount);

            // Check if we got any items (might be done)
            if (flexLine.ItemsInFlow.Count == 0)
            {
                FlexLine.ReturnList(flexLine.ItemsInFlow);
                break;
            }

            bool canSkipFlex = !performLayout && sizingModeCrossDim == SizingMode.StretchFit;

            // STEP 5: RESOLVING FLEXIBLE LENGTHS ON MAIN AXIS
            bool sizeBasedOnContent = false;
            if (sizingModeMainDim != SizingMode.StretchFit)
            {
                float minInnerWidth = style.ResolvedMinDimension(direction, Dimension.Width, ownerWidth, ownerWidth).UnwrapOr(float.NaN) - paddingAndBorderAxisRow;
                float maxInnerWidth = style.ResolvedMaxDimension(direction, Dimension.Width, ownerWidth, ownerWidth).UnwrapOr(float.NaN) - paddingAndBorderAxisRow;
                float minInnerHeight = style.ResolvedMinDimension(direction, Dimension.Height, ownerHeight, ownerWidth).UnwrapOr(float.NaN) - paddingAndBorderAxisColumn;
                float maxInnerHeight = style.ResolvedMaxDimension(direction, Dimension.Height, ownerHeight, ownerWidth).UnwrapOr(float.NaN) - paddingAndBorderAxisColumn;

                float minInnerMainDim = isMainAxisRow ? minInnerWidth : minInnerHeight;
                float maxInnerMainDim = isMainAxisRow ? maxInnerWidth : maxInnerHeight;

                if (Comparison.IsDefined(minInnerMainDim) && flexLine.SizeConsumed < minInnerMainDim)
                {
                    availableInnerMainDim = minInnerMainDim;
                }
                else if (Comparison.IsDefined(maxInnerMainDim) && flexLine.SizeConsumed > maxInnerMainDim)
                {
                    availableInnerMainDim = maxInnerMainDim;
                }
                else
                {
                    bool useLegacyStretchBehaviour = node.HasErrata(Errata.StretchFlexBasis);
                    if (!useLegacyStretchBehaviour &&
                        ((Comparison.IsDefined(flexLine.Layout.TotalFlexGrowFactors) &&
                          flexLine.Layout.TotalFlexGrowFactors == 0) ||
                         (Comparison.IsDefined(node.ResolveFlexGrow()) &&
                          node.ResolveFlexGrow() == 0)))
                    {
                        availableInnerMainDim = flexLine.SizeConsumed;
                    }
                    sizeBasedOnContent = !useLegacyStretchBehaviour;
                }
            }

            if (!sizeBasedOnContent && Comparison.IsDefined(availableInnerMainDim))
            {
                var layout = flexLine.Layout;
                layout.RemainingFreeSpace = availableInnerMainDim - flexLine.SizeConsumed;
                flexLine.Layout = layout;
            }
            else if (flexLine.SizeConsumed < 0)
            {
                var layout = flexLine.Layout;
                layout.RemainingFreeSpace = -flexLine.SizeConsumed;
                flexLine.Layout = layout;
            }

            if (!canSkipFlex)
            {
                ResolveFlexibleLength(
                    node, ref flexLine, mainAxis, crossAxis, direction,
                    ownerWidth, mainAxisOwnerSize,
                    availableInnerMainDim, availableInnerCrossDim,
                    availableInnerWidth, availableInnerHeight,
                    mainAxisOverflows, sizingModeCrossDim, performLayout,
                    ref layoutMarkerData, depth, generationCount);
            }

            node.SetLayoutHadOverflow(node.Layout.HadOverflow || flexLine.Layout.RemainingFreeSpace < 0);

            // STEP 6: MAIN-AXIS JUSTIFICATION & CROSS-AXIS SIZE DETERMINATION
            JustifyMainAxis(
                node, ref flexLine, mainAxis, crossAxis, direction,
                sizingModeMainDim, sizingModeCrossDim,
                mainAxisOwnerSize, ownerWidth,
                availableInnerMainDim, availableInnerCrossDim,
                availableInnerWidth, performLayout);

            float containerCrossAxis = availableInnerCrossDim;
            if (sizingModeCrossDim == SizingMode.MaxContent ||
                sizingModeCrossDim == SizingMode.FitContent)
            {
                containerCrossAxis =
                    BoundAxisUtils.BoundAxis(node, crossAxis, direction,
                        flexLine.Layout.CrossDim + paddingAndBorderAxisCross,
                        crossAxisOwnerSize, ownerWidth) - paddingAndBorderAxisCross;
            }

            if (!isNodeFlexWrap && sizingModeCrossDim == SizingMode.StretchFit)
            {
                var layout = flexLine.Layout;
                layout.CrossDim = availableInnerCrossDim;
                flexLine.Layout = layout;
            }

            if (!isNodeFlexWrap)
            {
                var layout = flexLine.Layout;
                layout.CrossDim =
                    BoundAxisUtils.BoundAxis(node, crossAxis, direction,
                        layout.CrossDim + paddingAndBorderAxisCross,
                        crossAxisOwnerSize, ownerWidth) - paddingAndBorderAxisCross;
                flexLine.Layout = layout;
            }

            // STEP 7: CROSS-AXIS ALIGNMENT
            if (performLayout)
            {
                foreach (var child in flexLine.ItemsInFlow)
                {
                    float leadingCrossDim = leadingPaddingAndBorderCross;
                    Align alignItem = AlignUtils.ResolveChildAlignment(node, child);

                    if (alignItem == Align.Stretch &&
                        !child.Style.FlexStartMarginIsAuto(crossAxis, direction) &&
                        !child.Style.FlexEndMarginIsAuto(crossAxis, direction))
                    {
                        if (!child.HasDefiniteLength(FlexDirectionUtils.Dimension(crossAxis), availableInnerCrossDim))
                        {
                            float childMainSize = child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(mainAxis));
                            var childStyle = child.Style;
                            float childCrossSize = childStyle.AspectRatio.IsDefined
                                ? child.Style.ComputeMarginForAxis(crossAxis, availableInnerWidth) +
                                  (isMainAxisRow
                                      ? childMainSize / childStyle.AspectRatio.Unwrap()
                                      : childMainSize * childStyle.AspectRatio.Unwrap())
                                : flexLine.Layout.CrossDim;

                            childMainSize += child.Style.ComputeMarginForAxis(mainAxis, availableInnerWidth);

                            SizingMode childMainSizingMode = SizingMode.StretchFit;
                            SizingMode childCrossSizingMode = SizingMode.StretchFit;
                            ConstrainMaxSizeForMode(child, direction, mainAxis,
                                availableInnerMainDim, availableInnerWidth,
                                ref childMainSizingMode, ref childMainSize);
                            ConstrainMaxSizeForMode(child, direction, crossAxis,
                                availableInnerCrossDim, availableInnerWidth,
                                ref childCrossSizingMode, ref childCrossSize);

                            float childW = isMainAxisRow ? childMainSize : childCrossSize;
                            float childH = !isMainAxisRow ? childMainSize : childCrossSize;

                            var alignContent = style.AlignContent;
                            bool crossAxisDoesNotGrow = alignContent != Align.Stretch && isNodeFlexWrap;
                            SizingMode childWidthSizingMode =
                                Comparison.IsUndefined(childW) || (!isMainAxisRow && crossAxisDoesNotGrow)
                                    ? SizingMode.MaxContent : SizingMode.StretchFit;
                            SizingMode childHeightSizingMode =
                                Comparison.IsUndefined(childH) || (isMainAxisRow && crossAxisDoesNotGrow)
                                    ? SizingMode.MaxContent : SizingMode.StretchFit;

                            CalculateLayoutInternal(
                                child, childW, childH, direction,
                                childWidthSizingMode, childHeightSizingMode,
                                availableInnerWidth, availableInnerHeight,
                                true, LayoutPassReason.Stretch,
                                ref layoutMarkerData, depth, generationCount);
                        }
                    }
                    else
                    {
                        float remainingCrossDim = containerCrossAxis -
                            child.DimensionWithMargin(crossAxis, availableInnerWidth);

                        if (child.Style.FlexStartMarginIsAuto(crossAxis, direction) &&
                            child.Style.FlexEndMarginIsAuto(crossAxis, direction))
                        {
                            leadingCrossDim += Comparison.MaxOrDefined(0f, remainingCrossDim / 2);
                        }
                        else if (child.Style.FlexEndMarginIsAuto(crossAxis, direction))
                        {
                            // No-Op
                        }
                        else if (child.Style.FlexStartMarginIsAuto(crossAxis, direction))
                        {
                            leadingCrossDim += Comparison.MaxOrDefined(0f, remainingCrossDim);
                        }
                        else if (alignItem == Align.FlexStart)
                        {
                            // No-Op
                        }
                        else if (alignItem == Align.Center)
                        {
                            leadingCrossDim += remainingCrossDim / 2;
                        }
                        else
                        {
                            leadingCrossDim += remainingCrossDim;
                        }
                    }

                    child.SetLayoutPosition(
                        child.Layout.GetPosition(FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis)) +
                            totalLineCrossDim + leadingCrossDim,
                        FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis));
                }
            }

            float appliedCrossGap = lineCount != 0 ? crossAxisGap : 0f;
            totalLineCrossDim += flexLine.Layout.CrossDim + appliedCrossGap;
            maxLineMainDim = Comparison.MaxOrDefined(maxLineMainDim, flexLine.Layout.MainDim);

            FlexLine.ReturnList(flexLine.ItemsInFlow);
            lineCount++;
        }

        // STEP 8: MULTI-LINE CONTENT ALIGNMENT
        if (performLayout && (isNodeFlexWrap || BaselineUtils.IsBaselineLayout(node)))
        {
            float leadPerLine = 0;
            float currentLead = leadingPaddingAndBorderCross;
            float extraSpacePerLine = 0;

            float unclampedCrossDim;
            if (sizingModeCrossDim == SizingMode.StretchFit)
            {
                unclampedCrossDim = availableInnerCrossDim + paddingAndBorderAxisCross;
            }
            else if (node.HasDefiniteLength(FlexDirectionUtils.Dimension(crossAxis), crossAxisOwnerSize))
            {
                unclampedCrossDim = node.GetResolvedDimension(
                    direction, FlexDirectionUtils.Dimension(crossAxis),
                    crossAxisOwnerSize, ownerWidth).UnwrapOr(0f);
            }
            else
            {
                unclampedCrossDim = totalLineCrossDim + paddingAndBorderAxisCross;
            }

            float innerCrossDim = BoundAxisUtils.BoundAxis(
                node, crossAxis, direction, unclampedCrossDim,
                crossAxisOwnerSize, ownerWidth) - paddingAndBorderAxisCross;

            float remainingAlignContentDim = innerCrossDim - totalLineCrossDim;

            var alignContent = remainingAlignContentDim >= 0
                ? style.AlignContent
                : AlignUtils.FallbackAlignment(style.AlignContent);

            switch (alignContent)
            {
                case Align.Start:
                case Align.End:
                    // No-Op
                    break;
                case Align.FlexEnd:
                    currentLead += remainingAlignContentDim;
                    break;
                case Align.Center:
                    currentLead += remainingAlignContentDim / 2;
                    break;
                case Align.Stretch:
                    extraSpacePerLine = remainingAlignContentDim / (float)lineCount;
                    break;
                case Align.SpaceAround:
                    currentLead += remainingAlignContentDim / (2f * lineCount);
                    leadPerLine = remainingAlignContentDim / (float)lineCount;
                    break;
                case Align.SpaceEvenly:
                    currentLead += remainingAlignContentDim / (float)(lineCount + 1);
                    leadPerLine = remainingAlignContentDim / (float)(lineCount + 1);
                    break;
                case Align.SpaceBetween:
                    if (lineCount > 1)
                        leadPerLine = remainingAlignContentDim / (float)(lineCount - 1);
                    break;
            }

            // Iterate through lines and reposition children
            var layoutChildren = node.GetLayoutableChildren();
            var enumerator = layoutChildren.GetEnumerator();
            bool hasMore = enumerator.MoveNext();

            for (int i = 0; i < lineCount; i++)
            {
                // First pass: compute line height and find end of line
                float lineHeight = 0;
                float maxAscentForCurrentLine = 0;
                float maxDescentForCurrentLine = 0;

                // Collect children in this line
                var lineStartEnumerator = enumerator;
                var lineChildren = new System.Collections.Generic.List<Node>();

                while (hasMore)
                {
                    var child = enumerator.Current;
                    if (child.Style.Display == Display.None)
                    {
                        hasMore = enumerator.MoveNext();
                        continue;
                    }
                    if (child.Style.PositionType != PositionType.Absolute)
                    {
                        if (child.LineIndex != i)
                            break;

                        lineChildren.Add(child);

                        if (child.IsLayoutDimensionDefined(crossAxis))
                        {
                            lineHeight = Comparison.MaxOrDefined(
                                lineHeight,
                                child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(crossAxis)) +
                                child.Style.ComputeMarginForAxis(crossAxis, availableInnerWidth));
                        }
                        if (AlignUtils.ResolveChildAlignment(node, child) == Align.Baseline)
                        {
                            float ascent = BaselineUtils.CalculateBaseline(child) +
                                child.Style.ComputeFlexStartMarginFloat(
                                    FlexDirection.Column, direction, availableInnerWidth);
                            float descent =
                                child.Layout.GetMeasuredDimension(Dimension.Height) +
                                child.Style.ComputeMarginForAxis(FlexDirection.Column, availableInnerWidth) -
                                ascent;
                            maxAscentForCurrentLine = Comparison.MaxOrDefined(maxAscentForCurrentLine, ascent);
                            maxDescentForCurrentLine = Comparison.MaxOrDefined(maxDescentForCurrentLine, descent);
                            lineHeight = Comparison.MaxOrDefined(
                                lineHeight, maxAscentForCurrentLine + maxDescentForCurrentLine);
                        }
                    }
                    hasMore = enumerator.MoveNext();
                }

                currentLead += i != 0 ? crossAxisGap : 0;
                lineHeight += extraSpacePerLine;

                // Second pass: position children in this line
                foreach (var child in lineChildren)
                {
                    if (child.Style.PositionType != PositionType.Absolute)
                    {
                        switch (AlignUtils.ResolveChildAlignment(node, child))
                        {
                            case Align.Start:
                            case Align.End:
                                // Not yet implemented
                                break;
                            case Align.FlexStart:
                                child.SetLayoutPosition(
                                    currentLead +
                                        child.Style.ComputeFlexStartPosition(crossAxis, direction, availableInnerWidth),
                                    FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis));
                                break;
                            case Align.FlexEnd:
                                child.SetLayoutPosition(
                                    currentLead + lineHeight -
                                        child.Style.ComputeFlexEndMarginFloat(crossAxis, direction, availableInnerWidth) -
                                        child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(crossAxis)),
                                    FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis));
                                break;
                            case Align.Center:
                            {
                                float childCrossSize = child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(crossAxis));
                                child.SetLayoutPosition(
                                    currentLead + (lineHeight - childCrossSize) / 2,
                                    FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis));
                                break;
                            }
                            case Align.Stretch:
                                child.SetLayoutPosition(
                                    currentLead +
                                        child.Style.ComputeFlexStartMarginFloat(crossAxis, direction, availableInnerWidth),
                                    FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis));

                                // Remeasure child with the line height
                                if (!child.HasDefiniteLength(FlexDirectionUtils.Dimension(crossAxis), availableInnerCrossDim))
                                {
                                    float childW = isMainAxisRow
                                        ? (child.Layout.GetMeasuredDimension(Dimension.Width) +
                                           child.Style.ComputeMarginForAxis(mainAxis, availableInnerWidth))
                                        : leadPerLine + lineHeight;
                                    float childH = !isMainAxisRow
                                        ? (child.Layout.GetMeasuredDimension(Dimension.Height) +
                                           child.Style.ComputeMarginForAxis(crossAxis, availableInnerWidth))
                                        : leadPerLine + lineHeight;

                                    if (!(Comparison.InexactEquals(childW,
                                              child.Layout.GetMeasuredDimension(Dimension.Width)) &&
                                          Comparison.InexactEquals(childH,
                                              child.Layout.GetMeasuredDimension(Dimension.Height))))
                                    {
                                        CalculateLayoutInternal(
                                            child, childW, childH, direction,
                                            SizingMode.StretchFit, SizingMode.StretchFit,
                                            availableInnerWidth, availableInnerHeight,
                                            true, LayoutPassReason.MultilineStretch,
                                            ref layoutMarkerData, depth, generationCount);
                                    }
                                }
                                break;
                            case Align.Baseline:
                                child.SetLayoutPosition(
                                    currentLead + maxAscentForCurrentLine -
                                        BaselineUtils.CalculateBaseline(child) +
                                        child.Style.ComputeFlexStartPosition(
                                            FlexDirection.Column, direction, availableInnerCrossDim),
                                    PhysicalEdge.Top);
                                break;
                        }
                    }
                }

                currentLead = currentLead + leadPerLine + lineHeight;
            }
        }

        // STEP 9: COMPUTING FINAL DIMENSIONS
        node.SetLayoutMeasuredDimension(
            BoundAxisUtils.BoundAxis(node, FlexDirection.Row, direction,
                availableWidth - marginAxisRow, ownerWidth, ownerWidth),
            Dimension.Width);
        node.SetLayoutMeasuredDimension(
            BoundAxisUtils.BoundAxis(node, FlexDirection.Column, direction,
                availableHeight - marginAxisColumn, ownerHeight, ownerWidth),
            Dimension.Height);

        // If content-based sizing
        if (sizingModeMainDim == SizingMode.MaxContent ||
            (style.Overflow != Overflow.Scroll && sizingModeMainDim == SizingMode.FitContent))
        {
            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, mainAxis, direction,
                    maxLineMainDim, mainAxisOwnerSize, ownerWidth),
                FlexDirectionUtils.Dimension(mainAxis));
        }
        else if (sizingModeMainDim == SizingMode.FitContent && style.Overflow == Overflow.Scroll)
        {
            node.SetLayoutMeasuredDimension(
                Comparison.MaxOrDefined(
                    Comparison.MinOrDefined(
                        availableInnerMainDim + paddingAndBorderAxisMain,
                        BoundAxisUtils.BoundAxisWithinMinAndMax(
                            node, direction, mainAxis,
                            new FloatOptional(maxLineMainDim),
                            mainAxisOwnerSize, ownerWidth).UnwrapOr(0f)),
                    paddingAndBorderAxisMain),
                FlexDirectionUtils.Dimension(mainAxis));
        }

        if (sizingModeCrossDim == SizingMode.MaxContent ||
            (style.Overflow != Overflow.Scroll && sizingModeCrossDim == SizingMode.FitContent))
        {
            node.SetLayoutMeasuredDimension(
                BoundAxisUtils.BoundAxis(node, crossAxis, direction,
                    totalLineCrossDim + paddingAndBorderAxisCross,
                    crossAxisOwnerSize, ownerWidth),
                FlexDirectionUtils.Dimension(crossAxis));
        }
        else if (sizingModeCrossDim == SizingMode.FitContent && style.Overflow == Overflow.Scroll)
        {
            node.SetLayoutMeasuredDimension(
                Comparison.MaxOrDefined(
                    Comparison.MinOrDefined(
                        availableInnerCrossDim + paddingAndBorderAxisCross,
                        BoundAxisUtils.BoundAxisWithinMinAndMax(
                            node, direction, crossAxis,
                            new FloatOptional(totalLineCrossDim + paddingAndBorderAxisCross),
                            crossAxisOwnerSize, ownerWidth).UnwrapOr(0f)),
                    paddingAndBorderAxisCross),
                FlexDirectionUtils.Dimension(crossAxis));
        }

        // Wrap-reverse
        if (performLayout && style.FlexWrap == Wrap.WrapReverse)
        {
            foreach (var child in node.GetLayoutableChildren())
            {
                if (child.Style.PositionType != PositionType.Absolute)
                {
                    child.SetLayoutPosition(
                        node.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(crossAxis)) -
                            child.Layout.GetPosition(FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis)) -
                            child.Layout.GetMeasuredDimension(FlexDirectionUtils.Dimension(crossAxis)),
                        FlexDirectionUtils.FlexStartPhysicalEdge(crossAxis));
                }
            }
        }

        if (performLayout)
        {
            // STEP 10: SETTING TRAILING POSITIONS FOR CHILDREN
            bool needsMainTrailingPos = FlexDirectionUtils.NeedsTrailingPosition(mainAxis);
            bool needsCrossTrailingPos = FlexDirectionUtils.NeedsTrailingPosition(crossAxis);

            if (needsMainTrailingPos || needsCrossTrailingPos)
            {
                foreach (var child in node.GetLayoutableChildren())
                {
                    if (child.Style.Display == Display.None ||
                        child.Style.PositionType == PositionType.Absolute)
                        continue;

                    if (needsMainTrailingPos)
                        TrailingPosition.SetChildTrailingPosition(node, child, mainAxis);
                    if (needsCrossTrailingPos)
                        TrailingPosition.SetChildTrailingPosition(node, child, crossAxis);
                }
            }

            // STEP 11: SIZING AND POSITIONING ABSOLUTE CHILDREN
            if (style.PositionType != PositionType.Static ||
                node.AlwaysFormsContainingBlock || depth == 1)
            {
                AbsoluteLayoutAlgorithm.LayoutAbsoluteDescendants(
                    node, node,
                    isMainAxisRow ? sizingModeMainDim : sizingModeCrossDim,
                    direction,
                    ref layoutMarkerData,
                    depth, generationCount,
                    0.0f, 0.0f,
                    availableInnerWidth, availableInnerHeight);
            }
        }
    }
}
