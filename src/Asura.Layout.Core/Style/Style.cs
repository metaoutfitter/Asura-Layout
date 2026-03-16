using System;
using System.Collections.Generic;
using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

namespace Asura.Layout.Core.Style;

/// <summary>
/// Holds all CSS-like properties for a yoga node.
/// Maps to yoga::Style. This is a class (reference semantics) because
/// it is large (~200+ bytes) and every node owns one.
/// </summary>
internal class Style
{
    public const float DefaultFlexGrow = 0.0f;
    public const float DefaultFlexShrink = 0.0f;
    public const float WebDefaultFlexShrink = 1.0f;

    private const int EdgeCount = 9;  // Edge enum: Left..All
    private const int GutterCount = 3; // Gutter enum: Column, Row, All
    private const int DimensionCount = 2; // Dimension enum: Width, Height

    // --- Enum properties ---
    public Direction Direction { get; set; } = Direction.Inherit;
    public FlexDirection FlexDirection { get; set; } = FlexDirection.Column;
    public Justify JustifyContent { get; set; } = Justify.FlexStart;
    public Justify JustifyItems { get; set; } = Justify.Stretch;
    public Justify JustifySelf { get; set; } = Justify.Auto;
    public Align AlignContent { get; set; } = Align.FlexStart;
    public Align AlignItems { get; set; } = Align.Stretch;
    public Align AlignSelf { get; set; } = Align.Auto;
    public PositionType PositionType { get; set; } = PositionType.Relative;
    public Wrap FlexWrap { get; set; } = Wrap.NoWrap;
    public Overflow Overflow { get; set; } = Overflow.Visible;
    public Display Display { get; set; } = Display.Flex;
    public BoxSizing BoxSizing { get; set; } = BoxSizing.BorderBox;

    // --- Float/number properties (stored in pool) ---
    private StyleValueHandle _flex;
    private StyleValueHandle _flexGrow;
    private StyleValueHandle _flexShrink;
    private StyleValueHandle _flexBasis = StyleValueHandle.Auto();
    private StyleValueHandle _aspectRatio;

    // --- Edge arrays (9 edges each) ---
    private readonly StyleValueHandle[] _margin = new StyleValueHandle[EdgeCount];
    private readonly StyleValueHandle[] _position = new StyleValueHandle[EdgeCount];
    private readonly StyleValueHandle[] _padding = new StyleValueHandle[EdgeCount];
    private readonly StyleValueHandle[] _border = new StyleValueHandle[EdgeCount];

    // --- Gap array (3 gutters) ---
    private readonly StyleValueHandle[] _gap = new StyleValueHandle[GutterCount];

    // --- Dimension arrays ---
    private readonly StyleValueHandle[] _dimensions = new StyleValueHandle[DimensionCount];
    private readonly StyleValueHandle[] _minDimensions = new StyleValueHandle[DimensionCount];
    private readonly StyleValueHandle[] _maxDimensions = new StyleValueHandle[DimensionCount];

    // --- Grid properties (lazy-initialized to reduce allocations for non-grid nodes) ---
    private List<GridTrackSize>? _gridTemplateColumns;
    private List<GridTrackSize>? _gridTemplateRows;
    private List<GridTrackSize>? _gridAutoColumns;
    private List<GridTrackSize>? _gridAutoRows;

    public List<GridTrackSize> GridTemplateColumns { get => _gridTemplateColumns ??= new(); set => _gridTemplateColumns = value; }
    public List<GridTrackSize> GridTemplateRows { get => _gridTemplateRows ??= new(); set => _gridTemplateRows = value; }
    public List<GridTrackSize> GridAutoColumns { get => _gridAutoColumns ??= new(); set => _gridAutoColumns = value; }
    public List<GridTrackSize> GridAutoRows { get => _gridAutoRows ??= new(); set => _gridAutoRows = value; }
    public GridLine GridColumnStart { get; set; } = new();
    public GridLine GridColumnEnd { get; set; } = new();
    public GridLine GridRowStart { get; set; } = new();
    public GridLine GridRowEnd { get; set; } = new();

    // --- Style value pool ---
    private StyleValuePool _pool;

    public Style()
    {
        // Dimensions default to Auto (matching C++ Style.h)
        _dimensions[0] = StyleValueHandle.Auto();
        _dimensions[1] = StyleValueHandle.Auto();
    }

    // === Flex property accessors ===

    public FloatOptional Flex
    {
        get => _pool.GetNumber(_flex);
        set => _pool.Store(ref _flex, value);
    }

    public float FlexGrow
    {
        get => _pool.GetNumber(_flexGrow).UnwrapOr(float.NaN);
        set => _pool.Store(ref _flexGrow, new FloatOptional(value));
    }

    public float FlexShrink
    {
        get => _pool.GetNumber(_flexShrink).UnwrapOr(float.NaN);
        set => _pool.Store(ref _flexShrink, new FloatOptional(value));
    }

    public StyleSizeLength FlexBasis
    {
        get => _pool.GetSize(_flexBasis);
        set => _pool.Store(ref _flexBasis, value);
    }

    public FloatOptional AspectRatio
    {
        get => _pool.GetNumber(_aspectRatio);
        set
        {
            // Match Yoga: treat 0 and infinity as undefined
            if (value == 0.0f || (value.IsDefined && float.IsInfinity(value.Unwrap())))
                _pool.Store(ref _aspectRatio, new FloatOptional());
            else
                _pool.Store(ref _aspectRatio, value);
        }
    }

    // === Margin ===

    public void SetMargin(Edge edge, StyleLength value) =>
        _pool.Store(ref _margin[(int)edge], value);

    public StyleLength GetMargin(Edge edge) =>
        _pool.GetLength(_margin[(int)edge]);

    public StyleLength GetResolvedMargin(Edge edge) =>
        ResolveEdge(_margin, edge);

    // === Position ===

    public void SetPosition(Edge edge, StyleLength value) =>
        _pool.Store(ref _position[(int)edge], value);

    public StyleLength GetPosition(Edge edge) =>
        _pool.GetLength(_position[(int)edge]);

    public StyleLength GetResolvedPosition(Edge edge) =>
        ResolveEdge(_position, edge);

    // === Padding ===

    public void SetPadding(Edge edge, StyleLength value) =>
        _pool.Store(ref _padding[(int)edge], value);

    public StyleLength GetPadding(Edge edge) =>
        _pool.GetLength(_padding[(int)edge]);

    public StyleLength GetResolvedPadding(Edge edge) =>
        ResolveEdge(_padding, edge);

    // === Border ===

    public void SetBorder(Edge edge, StyleLength value) =>
        _pool.Store(ref _border[(int)edge], value);

    public StyleLength GetBorder(Edge edge) =>
        _pool.GetLength(_border[(int)edge]);

    public StyleLength GetResolvedBorder(Edge edge) =>
        ResolveEdge(_border, edge);

    // === Gap ===

    public void SetGap(Gutter gutter, StyleLength value) =>
        _pool.Store(ref _gap[(int)gutter], value);

    public StyleLength GetGap(Gutter gutter) =>
        _pool.GetLength(_gap[(int)gutter]);

    public StyleLength GetResolvedGap(Gutter gutter)
    {
        if (_gap[(int)gutter].IsDefined)
            return _pool.GetLength(_gap[(int)gutter]);
        return _pool.GetLength(_gap[(int)Gutter.All]);
    }

    // === Dimensions ===

    public void SetDimension(Dimension axis, StyleSizeLength value) =>
        _pool.Store(ref _dimensions[(int)axis], value);

    public StyleSizeLength GetDimension(Dimension axis) =>
        _pool.GetSize(_dimensions[(int)axis]);

    public void SetMinDimension(Dimension axis, StyleSizeLength value) =>
        _pool.Store(ref _minDimensions[(int)axis], value);

    public StyleSizeLength GetMinDimension(Dimension axis) =>
        _pool.GetSize(_minDimensions[(int)axis]);

    public void SetMaxDimension(Dimension axis, StyleSizeLength value) =>
        _pool.Store(ref _maxDimensions[(int)axis], value);

    public StyleSizeLength GetMaxDimension(Dimension axis) =>
        _pool.GetSize(_maxDimensions[(int)axis]);

    // === Inset checks ===

    public bool HorizontalInsetsDefined =>
        _position[(int)Edge.Left].IsDefined ||
        _position[(int)Edge.Right].IsDefined ||
        _position[(int)Edge.All].IsDefined ||
        _position[(int)Edge.Horizontal].IsDefined ||
        _position[(int)Edge.Start].IsDefined ||
        _position[(int)Edge.End].IsDefined;

    public bool VerticalInsetsDefined =>
        _position[(int)Edge.Top].IsDefined ||
        _position[(int)Edge.Bottom].IsDefined ||
        _position[(int)Edge.All].IsDefined ||
        _position[(int)Edge.Vertical].IsDefined;

    // === Computed edge property methods (direction-aware) ===

    // These methods resolve logical edges to physical edges, then apply
    // the fallback chain: specific > logical (Start/End) > axis (Horizontal/Vertical) > All > undefined

    public StyleLength ComputeInlineStartMargin(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_margin, FlexDirectionUtils.InlineStartEdge(axis, direction), direction);

    public StyleLength ComputeInlineEndMargin(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_margin, FlexDirectionUtils.InlineEndEdge(axis, direction), direction);

    public StyleLength ComputeFlexStartMargin(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_margin, FlexDirectionUtils.FlexStartEdge(axis), direction);

    public StyleLength ComputeFlexEndMargin(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_margin, FlexDirectionUtils.FlexEndEdge(axis), direction);

    public StyleLength ComputeInlineStartPadding(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_padding, FlexDirectionUtils.InlineStartEdge(axis, direction), direction);

    public StyleLength ComputeInlineEndPadding(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_padding, FlexDirectionUtils.InlineEndEdge(axis, direction), direction);

    public StyleLength ComputeFlexStartPadding(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_padding, FlexDirectionUtils.FlexStartEdge(axis), direction);

    public StyleLength ComputeFlexEndPadding(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_padding, FlexDirectionUtils.FlexEndEdge(axis), direction);

    public StyleLength ComputeInlineStartBorder(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_border, FlexDirectionUtils.InlineStartEdge(axis, direction), direction);

    public StyleLength ComputeInlineEndBorder(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_border, FlexDirectionUtils.InlineEndEdge(axis, direction), direction);

    public StyleLength ComputeFlexStartBorder(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_border, FlexDirectionUtils.FlexStartEdge(axis), direction);

    public StyleLength ComputeFlexEndBorder(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_border, FlexDirectionUtils.FlexEndEdge(axis), direction);

    public StyleLength ComputeInlineStartPosition(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.InlineStartEdge(axis, direction), direction);

    public StyleLength ComputeInlineEndPosition(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.InlineEndEdge(axis, direction), direction);

    public StyleLength ComputeFlexStartPosition(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.FlexStartEdge(axis), direction);

    public StyleLength ComputeFlexEndPosition(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.FlexEndEdge(axis), direction);

    public StyleLength ComputeColumnGap()
    {
        if (_gap[(int)Gutter.Column].IsDefined)
            return _pool.GetLength(_gap[(int)Gutter.Column]);
        return _pool.GetLength(_gap[(int)Gutter.All]);
    }

    public StyleLength ComputeRowGap()
    {
        if (_gap[(int)Gutter.Row].IsDefined)
            return _pool.GetLength(_gap[(int)Gutter.Row]);
        return _pool.GetLength(_gap[(int)Gutter.All]);
    }

    // === Computed float-returning property methods (matching C++ Style) ===

    public float ComputeFlexStartPosition(FlexDirection axis, Direction direction, float axisSize) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.FlexStartEdge(axis), direction).Resolve(axisSize).UnwrapOr(0f);

    public float ComputeFlexEndPosition(FlexDirection axis, Direction direction, float axisSize) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.FlexEndEdge(axis), direction).Resolve(axisSize).UnwrapOr(0f);

    public float ComputeInlineStartPosition(FlexDirection axis, Direction direction, float axisSize) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.InlineStartEdge(axis, direction), direction).Resolve(axisSize).UnwrapOr(0f);

    public float ComputeInlineEndPosition(FlexDirection axis, Direction direction, float axisSize) =>
        ComputeEdgeValue(_position, FlexDirectionUtils.InlineEndEdge(axis, direction), direction).Resolve(axisSize).UnwrapOr(0f);

    public float ComputeFlexStartMarginFloat(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeFlexStartMargin(axis, direction).Resolve(widthSize).UnwrapOr(0f);

    public float ComputeInlineStartMarginFloat(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeInlineStartMargin(axis, direction).Resolve(widthSize).UnwrapOr(0f);

    public float ComputeFlexEndMarginFloat(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeFlexEndMargin(axis, direction).Resolve(widthSize).UnwrapOr(0f);

    public float ComputeInlineEndMarginFloat(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeInlineEndMargin(axis, direction).Resolve(widthSize).UnwrapOr(0f);

    public float ComputeFlexStartBorderFloat(FlexDirection axis, Direction direction) =>
        Comparison.MaxOrDefined(ComputeFlexStartBorder(axis, direction).Resolve(0f).Unwrap(), 0f);

    public float ComputeInlineStartBorderFloat(FlexDirection axis, Direction direction) =>
        Comparison.MaxOrDefined(ComputeInlineStartBorder(axis, direction).Resolve(0f).Unwrap(), 0f);

    public float ComputeFlexEndBorderFloat(FlexDirection axis, Direction direction) =>
        Comparison.MaxOrDefined(ComputeFlexEndBorder(axis, direction).Resolve(0f).Unwrap(), 0f);

    public float ComputeInlineEndBorderFloat(FlexDirection axis, Direction direction) =>
        Comparison.MaxOrDefined(ComputeInlineEndBorder(axis, direction).Resolve(0f).Unwrap(), 0f);

    public float ComputeFlexStartPaddingFloat(FlexDirection axis, Direction direction, float widthSize) =>
        Comparison.MaxOrDefined(ComputeFlexStartPadding(axis, direction).Resolve(widthSize).Unwrap(), 0f);

    public float ComputeInlineStartPaddingFloat(FlexDirection axis, Direction direction, float widthSize) =>
        Comparison.MaxOrDefined(ComputeInlineStartPadding(axis, direction).Resolve(widthSize).Unwrap(), 0f);

    public float ComputeFlexEndPaddingFloat(FlexDirection axis, Direction direction, float widthSize) =>
        Comparison.MaxOrDefined(ComputeFlexEndPadding(axis, direction).Resolve(widthSize).Unwrap(), 0f);

    public float ComputeInlineEndPaddingFloat(FlexDirection axis, Direction direction, float widthSize) =>
        Comparison.MaxOrDefined(ComputeInlineEndPadding(axis, direction).Resolve(widthSize).Unwrap(), 0f);

    public float ComputeInlineStartPaddingAndBorder(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeInlineStartPaddingFloat(axis, direction, widthSize) + ComputeInlineStartBorderFloat(axis, direction);

    public float ComputeFlexStartPaddingAndBorder(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeFlexStartPaddingFloat(axis, direction, widthSize) + ComputeFlexStartBorderFloat(axis, direction);

    public float ComputeInlineEndPaddingAndBorder(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeInlineEndPaddingFloat(axis, direction, widthSize) + ComputeInlineEndBorderFloat(axis, direction);

    public float ComputeFlexEndPaddingAndBorder(FlexDirection axis, Direction direction, float widthSize) =>
        ComputeFlexEndPaddingFloat(axis, direction, widthSize) + ComputeFlexEndBorderFloat(axis, direction);

    public float ComputePaddingAndBorderForDimension(Direction direction, Dimension dimension, float widthSize)
    {
        var flexDir = dimension == Dimension.Width ? FlexDirection.Row : FlexDirection.Column;
        return ComputeFlexStartPaddingAndBorder(flexDir, direction, widthSize) +
               ComputeFlexEndPaddingAndBorder(flexDir, direction, widthSize);
    }

    public float ComputeMarginForAxis(FlexDirection axis, float widthSize) =>
        ComputeInlineStartMarginFloat(axis, Direction.LTR, widthSize) +
        ComputeInlineEndMarginFloat(axis, Direction.LTR, widthSize);

    public float ComputeGapForAxis(FlexDirection axis, float ownerSize)
    {
        var gap = FlexDirectionUtils.IsRow(axis) ? ComputeColumnGap() : ComputeRowGap();
        return Comparison.MaxOrDefined(gap.Resolve(ownerSize).UnwrapOr(float.NaN), 0f);
    }

    public bool FlexStartMarginIsAuto(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_margin, FlexDirectionUtils.FlexStartEdge(axis), direction).IsAuto;

    public bool FlexEndMarginIsAuto(FlexDirection axis, Direction direction) =>
        ComputeEdgeValue(_margin, FlexDirectionUtils.FlexEndEdge(axis), direction).IsAuto;

    // === Position definition/auto checks (used by AbsoluteLayout) ===

    public bool IsInlineStartPositionDefined(FlexDirection axis, Direction direction) =>
        ComputeInlineStartPosition(axis, direction).IsDefined;

    public bool IsInlineEndPositionDefined(FlexDirection axis, Direction direction) =>
        ComputeInlineEndPosition(axis, direction).IsDefined;

    public bool IsInlineStartPositionAuto(FlexDirection axis, Direction direction) =>
        ComputeInlineStartPosition(axis, direction).IsAuto;

    public bool IsInlineEndPositionAuto(FlexDirection axis, Direction direction) =>
        ComputeInlineEndPosition(axis, direction).IsAuto;

    public bool IsFlexStartPositionDefined(FlexDirection axis, Direction direction) =>
        ComputeFlexStartPosition(axis, direction).IsDefined;

    public bool IsFlexEndPositionDefined(FlexDirection axis, Direction direction) =>
        ComputeFlexEndPosition(axis, direction).IsDefined;

    public bool IsFlexStartPositionAuto(FlexDirection axis, Direction direction) =>
        ComputeFlexStartPosition(axis, direction).IsAuto;

    public bool IsFlexEndPositionAuto(FlexDirection axis, Direction direction) =>
        ComputeFlexEndPosition(axis, direction).IsAuto;

    public float ComputeBorderForAxis(FlexDirection axis) =>
        ComputeInlineStartBorderFloat(axis, Direction.LTR) +
        ComputeInlineEndBorderFloat(axis, Direction.LTR);

    public FloatOptional ResolvedMinDimension(Direction direction, Dimension axis, float referenceLength, float ownerWidth)
    {
        var value = GetMinDimension(axis).Resolve(referenceLength);
        if (BoxSizing == BoxSizing.BorderBox) return value;
        var paddingAndBorder = new FloatOptional(ComputePaddingAndBorderForDimension(direction, axis, ownerWidth));
        return value.IsDefined ? new FloatOptional(value.Unwrap() + (paddingAndBorder.IsDefined ? paddingAndBorder.Unwrap() : 0f)) : value;
    }

    public FloatOptional ResolvedMaxDimension(Direction direction, Dimension axis, float referenceLength, float ownerWidth)
    {
        var value = GetMaxDimension(axis).Resolve(referenceLength);
        if (BoxSizing == BoxSizing.BorderBox) return value;
        var paddingAndBorder = new FloatOptional(ComputePaddingAndBorderForDimension(direction, axis, ownerWidth));
        return value.IsDefined ? new FloatOptional(value.Unwrap() + (paddingAndBorder.IsDefined ? paddingAndBorder.Unwrap() : 0f)) : value;
    }

    // === Auto margin check ===

    /// <summary>
    /// Returns true if the margin for the given edge resolves to Auto.
    /// </summary>
    public bool IsMarginAuto(Edge edge) => GetResolvedMargin(edge).IsAuto;

    // === Private edge resolution ===

    /// <summary>
    /// Resolves an edge value without direction context.
    /// Fallback: specific physical edge > axis (Horizontal/Vertical) > All > undefined.
    /// For logical edges (Start/End), returns the direct value only.
    /// </summary>
    private StyleLength ResolveEdge(StyleValueHandle[] edges, Edge edge)
    {
        // If the specific edge is defined, return it
        if (edges[(int)edge].IsDefined)
            return _pool.GetLength(edges[(int)edge]);

        // For physical edges, try the axis fallback
        switch (edge)
        {
            case Edge.Left:
            case Edge.Right:
                if (edges[(int)Edge.Horizontal].IsDefined)
                    return _pool.GetLength(edges[(int)Edge.Horizontal]);
                break;
            case Edge.Top:
            case Edge.Bottom:
                if (edges[(int)Edge.Vertical].IsDefined)
                    return _pool.GetLength(edges[(int)Edge.Vertical]);
                break;
        }

        // Fall back to All
        if (edges[(int)Edge.All].IsDefined)
            return _pool.GetLength(edges[(int)Edge.All]);

        return StyleLength.Undefined();
    }

    /// <summary>
    /// Resolves an edge value with direction context (for computing physical from logical).
    /// This is the full Yoga resolution chain:
    ///
    /// For Left edge:
    ///   1. Edge.Left
    ///   2. Edge.Start (if LTR) or Edge.End (if RTL)
    ///   3. Edge.Horizontal
    ///   4. Edge.All
    ///
    /// For Right edge:
    ///   1. Edge.Right
    ///   2. Edge.End (if LTR) or Edge.Start (if RTL)
    ///   3. Edge.Horizontal
    ///   4. Edge.All
    ///
    /// For Top edge:
    ///   1. Edge.Top
    ///   2. Edge.Vertical
    ///   3. Edge.All
    ///
    /// For Bottom edge:
    ///   1. Edge.Bottom
    ///   2. Edge.Vertical
    ///   3. Edge.All
    /// </summary>
    private StyleLength ComputeEdgeValue(StyleValueHandle[] edges, Edge physicalEdge, Direction direction)
    {
        switch (physicalEdge)
        {
            case Edge.Left:
                return ComputeLeftEdge(edges, direction);
            case Edge.Top:
                return ComputeTopEdge(edges);
            case Edge.Right:
                return ComputeRightEdge(edges, direction);
            case Edge.Bottom:
                return ComputeBottomEdge(edges);
            default:
                // For non-physical edges, just do basic resolution
                return ResolveEdge(edges, physicalEdge);
        }
    }

    private StyleLength ComputeLeftEdge(StyleValueHandle[] edges, Direction direction)
    {
        // 1. Logical: Start (LTR) or End (RTL)
        var logicalEdge = direction == Direction.LTR ? Edge.Start : Edge.End;
        if (edges[(int)logicalEdge].IsDefined)
            return _pool.GetLength(edges[(int)logicalEdge]);

        // 2. Physical: Edge.Left
        if (edges[(int)Edge.Left].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Left]);

        // 3. Axis: Horizontal
        if (edges[(int)Edge.Horizontal].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Horizontal]);

        // 4. All
        if (edges[(int)Edge.All].IsDefined)
            return _pool.GetLength(edges[(int)Edge.All]);

        return StyleLength.Undefined();
    }

    private StyleLength ComputeTopEdge(StyleValueHandle[] edges)
    {
        // 1. Specific: Edge.Top
        if (edges[(int)Edge.Top].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Top]);

        // 2. Axis: Vertical
        if (edges[(int)Edge.Vertical].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Vertical]);

        // 3. All
        if (edges[(int)Edge.All].IsDefined)
            return _pool.GetLength(edges[(int)Edge.All]);

        return StyleLength.Undefined();
    }

    private StyleLength ComputeRightEdge(StyleValueHandle[] edges, Direction direction)
    {
        // 1. Logical: End (LTR) or Start (RTL)
        var logicalEdge = direction == Direction.LTR ? Edge.End : Edge.Start;
        if (edges[(int)logicalEdge].IsDefined)
            return _pool.GetLength(edges[(int)logicalEdge]);

        // 2. Physical: Edge.Right
        if (edges[(int)Edge.Right].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Right]);

        // 3. Axis: Horizontal
        if (edges[(int)Edge.Horizontal].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Horizontal]);

        // 4. All
        if (edges[(int)Edge.All].IsDefined)
            return _pool.GetLength(edges[(int)Edge.All]);

        return StyleLength.Undefined();
    }

    private StyleLength ComputeBottomEdge(StyleValueHandle[] edges)
    {
        // 1. Specific: Edge.Bottom
        if (edges[(int)Edge.Bottom].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Bottom]);

        // 2. Axis: Vertical
        if (edges[(int)Edge.Vertical].IsDefined)
            return _pool.GetLength(edges[(int)Edge.Vertical]);

        // 3. All
        if (edges[(int)Edge.All].IsDefined)
            return _pool.GetLength(edges[(int)Edge.All]);

        return StyleLength.Undefined();
    }
}
