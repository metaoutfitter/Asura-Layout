// Port of yoga/algorithm/CalculateLayout.cpp
// This is the main entry point and cache wrapper.

namespace Asura.Layout.Core.Algorithm;

using System;
using System.Threading;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Event;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Numeric;
using Asura.Layout.Core.Style;

/// <summary>
/// Data tracked during a layout pass for diagnostics.
/// </summary>
internal struct LayoutData
{
    public int Layouts;
    public int Measures;
    public int CachedLayouts;
    public int CachedMeasures;
    public int MeasureCallbacks;
#pragma warning disable CS0649 // Diagnostic counter, assigned by future instrumentation
    public int MaxMeasureCache;
#pragma warning restore CS0649
}

/// <summary>
/// Main layout algorithm. Static partial class matching C++ calculateLayout / calculateLayoutImpl / calculateLayoutInternal.
/// </summary>
internal static partial class LayoutAlgorithm
{
    private static int _currentGenerationCount;

    /// <summary>
    /// Public entry point — mirrors yoga::calculateLayout.
    /// </summary>
    public static void Calculate(
        Node node,
        float ownerWidth,
        float ownerHeight,
        Direction ownerDirection)
    {
        LayoutEvent.RaiseLayoutPassStart(node, LayoutPassReason.Initial);
        var markerData = new LayoutData();

        Interlocked.Increment(ref _currentGenerationCount);
        node.ProcessDimensions();

        var direction = node.ResolveDirection(ownerDirection);

        float width = float.NaN;
        SizingMode widthSizingMode = SizingMode.MaxContent;
        var style = node.Style;

        if (node.HasDefiniteLength(Dimension.Width, ownerWidth))
        {
            width = node.GetResolvedDimension(direction, Dimension.Width, ownerWidth, ownerWidth).UnwrapOr(float.NaN) +
                    style.ComputeMarginForAxis(FlexDirection.Row, ownerWidth);
            widthSizingMode = SizingMode.StretchFit;
        }
        else if (style.ResolvedMaxDimension(direction, Dimension.Width, ownerWidth, ownerWidth).IsDefined)
        {
            width = style.ResolvedMaxDimension(direction, Dimension.Width, ownerWidth, ownerWidth).Unwrap();
            widthSizingMode = SizingMode.FitContent;
        }
        else
        {
            width = ownerWidth;
            widthSizingMode = Comparison.IsUndefined(width) ? SizingMode.MaxContent : SizingMode.StretchFit;
        }

        float height = float.NaN;
        SizingMode heightSizingMode = SizingMode.MaxContent;
        if (node.HasDefiniteLength(Dimension.Height, ownerHeight))
        {
            height = node.GetResolvedDimension(direction, Dimension.Height, ownerHeight, ownerWidth).UnwrapOr(float.NaN) +
                     style.ComputeMarginForAxis(FlexDirection.Column, ownerWidth);
            heightSizingMode = SizingMode.StretchFit;
        }
        else if (style.ResolvedMaxDimension(direction, Dimension.Height, ownerHeight, ownerWidth).IsDefined)
        {
            height = style.ResolvedMaxDimension(direction, Dimension.Height, ownerHeight, ownerWidth).Unwrap();
            heightSizingMode = SizingMode.FitContent;
        }
        else
        {
            height = ownerHeight;
            heightSizingMode = Comparison.IsUndefined(height) ? SizingMode.MaxContent : SizingMode.StretchFit;
        }

        if (CalculateLayoutInternal(
                node, width, height, ownerDirection,
                widthSizingMode, heightSizingMode,
                ownerWidth, ownerHeight,
                true, LayoutPassReason.Initial,
                ref markerData, 0, (uint)_currentGenerationCount))
        {
            node.SetPosition(node.Layout.Direction, ownerWidth, ownerHeight);
            RoundLayoutResultsToPixelGrid(node, 0.0f, 0.0f);
        }

        LayoutEvent.RaiseLayoutPassEnd(node);
    }

    /// <summary>
    /// Cache wrapper — mirrors yoga::calculateLayoutInternal.
    /// Returns true if layout was actually performed.
    /// </summary>
    internal static bool CalculateLayoutInternal(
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
        var layout = node.Layout;
        depth++;

        bool needToVisitNode =
            (node.IsDirty && layout.GenerationCount != generationCount) ||
            layout.ConfigVersion != node.Config.Version ||
            layout.LastOwnerDirection != ownerDirection;

        if (needToVisitNode)
        {
            layout.NextCachedMeasurementsIndex = 0;
            layout.CachedLayout.AvailableWidth = -1;
            layout.CachedLayout.AvailableHeight = -1;
            layout.CachedLayout.WidthSizingMode = SizingMode.MaxContent;
            layout.CachedLayout.HeightSizingMode = SizingMode.MaxContent;
            layout.CachedLayout.ComputedWidth = -1;
            layout.CachedLayout.ComputedHeight = -1;
        }

        bool hasCachedResult = false;
        float cachedWidth = float.NaN;
        float cachedHeight = float.NaN;
        int cachedIndex = -1; // -1 = no cache, -2 = cached layout

        if (node.HasMeasureFunc)
        {
            float marginAxisRow = node.Style.ComputeMarginForAxis(FlexDirection.Row, ownerWidth);
            float marginAxisColumn = node.Style.ComputeMarginForAxis(FlexDirection.Column, ownerWidth);

            if (LayoutCache.CanUseCachedMeasurement(
                    widthSizingMode, availableWidth,
                    heightSizingMode, availableHeight,
                    layout.CachedLayout.WidthSizingMode, layout.CachedLayout.AvailableWidth,
                    layout.CachedLayout.HeightSizingMode, layout.CachedLayout.AvailableHeight,
                    layout.CachedLayout.ComputedWidth, layout.CachedLayout.ComputedHeight))
            {
                hasCachedResult = true;

                cachedWidth = layout.CachedLayout.ComputedWidth;
                cachedHeight = layout.CachedLayout.ComputedHeight;
            }
            else
            {
                for (int i = 0; i < (int)layout.NextCachedMeasurementsIndex; i++)
                {
                    if (LayoutCache.CanUseCachedMeasurement(
                            widthSizingMode, availableWidth,
                            heightSizingMode, availableHeight,
                            layout.CachedMeasurements[i].WidthSizingMode, layout.CachedMeasurements[i].AvailableWidth,
                            layout.CachedMeasurements[i].HeightSizingMode, layout.CachedMeasurements[i].AvailableHeight,
                            layout.CachedMeasurements[i].ComputedWidth, layout.CachedMeasurements[i].ComputedHeight))
                    {
                        hasCachedResult = true;
                        cachedIndex = i;
                        cachedWidth = layout.CachedMeasurements[i].ComputedWidth;
                        cachedHeight = layout.CachedMeasurements[i].ComputedHeight;
                        break;
                    }
                }
            }
        }
        else if (performLayout)
        {
            if (Comparison.InexactEquals(layout.CachedLayout.AvailableWidth, availableWidth) &&
                Comparison.InexactEquals(layout.CachedLayout.AvailableHeight, availableHeight) &&
                layout.CachedLayout.WidthSizingMode == widthSizingMode &&
                layout.CachedLayout.HeightSizingMode == heightSizingMode)
            {
                hasCachedResult = true;

                cachedWidth = layout.CachedLayout.ComputedWidth;
                cachedHeight = layout.CachedLayout.ComputedHeight;
            }
        }
        else
        {
            for (int i = 0; i < (int)layout.NextCachedMeasurementsIndex; i++)
            {
                if (Comparison.InexactEquals(layout.CachedMeasurements[i].AvailableWidth, availableWidth) &&
                    Comparison.InexactEquals(layout.CachedMeasurements[i].AvailableHeight, availableHeight) &&
                    layout.CachedMeasurements[i].WidthSizingMode == widthSizingMode &&
                    layout.CachedMeasurements[i].HeightSizingMode == heightSizingMode)
                {
                    hasCachedResult = true;
                    cachedIndex = i;
                    cachedWidth = layout.CachedMeasurements[i].ComputedWidth;
                    cachedHeight = layout.CachedMeasurements[i].ComputedHeight;
                    break;
                }
            }
        }

        if (!needToVisitNode && hasCachedResult)
        {
            layout.SetMeasuredDimension(Dimension.Width, cachedWidth);
            layout.SetMeasuredDimension(Dimension.Height, cachedHeight);
            if (performLayout) layoutMarkerData.CachedLayouts++;
            else layoutMarkerData.CachedMeasures++;
        }
        else
        {
            CalculateLayoutImpl(
                node, availableWidth, availableHeight,
                ownerDirection, widthSizingMode, heightSizingMode,
                ownerWidth, ownerHeight,
                performLayout, reason,
                ref layoutMarkerData, depth, generationCount);

            layout.LastOwnerDirection = ownerDirection;
            layout.ConfigVersion = node.Config.Version;

            if (!hasCachedResult)
            {
                if (layout.NextCachedMeasurementsIndex == LayoutResults.MaxCachedMeasurements)
                    layout.NextCachedMeasurementsIndex = 0;

                if (performLayout)
                {
                    layout.CachedLayout.AvailableWidth = availableWidth;
                    layout.CachedLayout.AvailableHeight = availableHeight;
                    layout.CachedLayout.WidthSizingMode = widthSizingMode;
                    layout.CachedLayout.HeightSizingMode = heightSizingMode;
                    layout.CachedLayout.ComputedWidth = layout.GetMeasuredDimension(Dimension.Width);
                    layout.CachedLayout.ComputedHeight = layout.GetMeasuredDimension(Dimension.Height);
                }
                else
                {
                    var idx = (int)layout.NextCachedMeasurementsIndex;
                    layout.CachedMeasurements[idx].AvailableWidth = availableWidth;
                    layout.CachedMeasurements[idx].AvailableHeight = availableHeight;
                    layout.CachedMeasurements[idx].WidthSizingMode = widthSizingMode;
                    layout.CachedMeasurements[idx].HeightSizingMode = heightSizingMode;
                    layout.CachedMeasurements[idx].ComputedWidth = layout.GetMeasuredDimension(Dimension.Width);
                    layout.CachedMeasurements[idx].ComputedHeight = layout.GetMeasuredDimension(Dimension.Height);
                    layout.NextCachedMeasurementsIndex++;
                }
            }
        }

        if (performLayout)
        {
            node.SetLayoutDimension(layout.GetMeasuredDimension(Dimension.Width), Dimension.Width);
            node.SetLayoutDimension(layout.GetMeasuredDimension(Dimension.Height), Dimension.Height);
            node.SetHasNewLayout(true);
            node.SetDirty(false);
        }

        layout.GenerationCount = generationCount;

        return needToVisitNode || !hasCachedResult;
    }

    /// <summary>
    /// Rounds all layout results to the pixel grid. Mirrors yoga::roundLayoutResultsToPixelGrid.
    /// </summary>
    private static void RoundLayoutResultsToPixelGrid(Node node, float absoluteLeft, float absoluteTop)
    {
        var config = node.Config;
        float pointScaleFactor = config.PointScaleFactor;
        if (pointScaleFactor == 0f) return;

        float nodeLeft = node.Layout.GetPosition(PhysicalEdge.Left);
        float nodeTop = node.Layout.GetPosition(PhysicalEdge.Top);

        float nodeWidth = node.Layout.GetDimension(Dimension.Width);
        float nodeHeight = node.Layout.GetDimension(Dimension.Height);

        float absoluteNodeLeft = absoluteLeft + nodeLeft;
        float absoluteNodeTop = absoluteTop + nodeTop;

        float absoluteNodeRight = absoluteNodeLeft + nodeWidth;
        float absoluteNodeBottom = absoluteNodeTop + nodeHeight;

        // Round position
        bool textRounding = node.NodeType == NodeType.Text;

        node.SetLayoutPosition(
            (float)PixelGrid.RoundValueToPixelGrid(nodeLeft, pointScaleFactor, false, textRounding),
            PhysicalEdge.Left);
        node.SetLayoutPosition(
            (float)PixelGrid.RoundValueToPixelGrid(nodeTop, pointScaleFactor, false, textRounding),
            PhysicalEdge.Top);

        // Round right and bottom by rounding width and height
        bool hasFractionalWidth =
            !IsEqual(MathF.Truncate(nodeWidth * pointScaleFactor) / pointScaleFactor, nodeWidth);
        bool hasFractionalHeight =
            !IsEqual(MathF.Truncate(nodeHeight * pointScaleFactor) / pointScaleFactor, nodeHeight);

        node.SetLayoutDimension(
            (float)PixelGrid.RoundValueToPixelGrid(absoluteNodeRight, pointScaleFactor, textRounding && hasFractionalWidth, textRounding && !hasFractionalWidth) -
            (float)PixelGrid.RoundValueToPixelGrid(absoluteNodeLeft, pointScaleFactor, false, textRounding),
            Dimension.Width);
        node.SetLayoutDimension(
            (float)PixelGrid.RoundValueToPixelGrid(absoluteNodeBottom, pointScaleFactor, textRounding && hasFractionalHeight, textRounding && !hasFractionalHeight) -
            (float)PixelGrid.RoundValueToPixelGrid(absoluteNodeTop, pointScaleFactor, false, textRounding),
            Dimension.Height);

        for (int i = 0; i < node.GetDirectChildCount(); i++)
        {
            RoundLayoutResultsToPixelGrid(node.GetChild(i), absoluteNodeLeft, absoluteNodeTop);
        }
    }

    private static bool IsEqual(float a, float b) => MathF.Abs(a - b) < 0.0001f;
}
