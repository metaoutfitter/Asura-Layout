namespace Asura.Layout.Core.Node;

using System;
using System.Collections.Generic;
using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;
using Asura.Layout.Core.Style;

/// <summary>
/// Measurement result returned by a MeasureFunc callback.
/// </summary>
internal struct MeasureOutput
{
    public float Width;
    public float Height;

    public MeasureOutput(float width, float height)
    {
        Width = width;
        Height = height;
    }
}

/// <summary>
/// Delegate for custom measurement of leaf nodes (e.g. text).
/// </summary>
internal delegate MeasureOutput MeasureFunc(
    Node node, float width, MeasureMode widthMode, float height, MeasureMode heightMode);

/// <summary>
/// Delegate for custom baseline calculation.
/// </summary>
internal delegate float BaselineFunc(Node node, float width, float height);

/// <summary>
/// Delegate called when a node is marked dirty.
/// </summary>
internal delegate void DirtiedFunc(Node node);

/// <summary>
/// Central class of the layout engine. Each node owns a Style (input)
/// and LayoutResults (output). Nodes form a tree via parent/child relationships.
/// Maps to yoga::Node.
/// </summary>
internal class Node
{
    // --- Fields ---
    private Style style_;
    private LayoutResults layout_;
    private List<Node>? children_;
    private List<Node> Children => children_ ??= new List<Node>();
    private Node? owner_;
    private Config config_;

    private bool hasNewLayout_;
    private bool isDirty_;
    private bool isReferenceBaseline_;
    private bool alwaysFormsContainingBlock_;
    private NodeType nodeType_;

    private MeasureFunc? measureFunc_;
    private BaselineFunc? baselineFunc_;
    private DirtiedFunc? dirtiedFunc_;

    private int lineIndex_;
    private int contentsChildrenCount_;
    private StyleSizeLength processedDimensionWidth_ = StyleSizeLength.Undefined();
    private StyleSizeLength processedDimensionHeight_ = StyleSizeLength.Undefined();

    // --- Constructor ---

    public Node(Config config)
    {
        config_ = config;
        style_ = new Style();
        layout_ = new LayoutResults();
        owner_ = null;
        hasNewLayout_ = true;
        isDirty_ = true;
        isReferenceBaseline_ = false;
        alwaysFormsContainingBlock_ = false;
        nodeType_ = NodeType.Default;
        lineIndex_ = 0;
        contentsChildrenCount_ = 0;

        if (config.UseWebDefaults)
        {
            style_.FlexDirection = FlexDirection.Row;
            style_.AlignContent = Align.Stretch;
        }
    }

    // --- Properties ---

    public Style Style => style_;
    public LayoutResults Layout => layout_;

    public Node? Owner
    {
        get => owner_;
        set => owner_ = value;
    }

    public Config Config
    {
        get => config_;
        set => config_ = value;
    }

    /// <summary>
    /// Returns the count of direct children plus transitive children visible
    /// through display:contents nodes.
    /// </summary>
    public int ChildCount => (children_?.Count ?? 0);

    public bool IsDirty
    {
        get => isDirty_;
        set => isDirty_ = value;
    }

    public bool HasNewLayout => hasNewLayout_;

    public NodeType NodeType
    {
        get => nodeType_;
        set => nodeType_ = value;
    }

    public int LineIndex
    {
        get => lineIndex_;
        set => lineIndex_ = value;
    }

    public bool AlwaysFormsContainingBlock
    {
        get => alwaysFormsContainingBlock_;
        set => alwaysFormsContainingBlock_ = value;
    }

    public bool IsReferenceBaseline
    {
        get => isReferenceBaseline_;
        set => isReferenceBaseline_ = value;
    }

    public bool HasMeasureFunc => measureFunc_ != null;
    public bool HasBaselineFunc => baselineFunc_ != null;

    public bool HasContentsChildren => contentsChildrenCount_ != 0;

    // --- Child management ---

    /// <summary>
    /// Returns the number of direct children (not including transitive contents children).
    /// Used internally by LayoutableChildren enumerator.
    /// </summary>
    public int GetDirectChildCount() => children_?.Count ?? 0;

    public Node GetChild(int index) => children_![index];

    public void InsertChild(Node child, int index)
    {
        if (child.owner_ != null)
        {
            // Child already has an owner — would need to be removed first
            // In Yoga this is handled by clearing the owner first
        }

        if (HasMeasureFunc)
        {
            throw new InvalidOperationException(
                "Cannot add child: Nodes with measure functions cannot have children.");
        }

        Children.Insert(index, child);
        child.owner_ = this;

        // If the child is a display:contents node, count it
        if (child.style_.Display == Display.Contents)
        {
            contentsChildrenCount_++;
        }

        MarkDirtyAndPropagate();
    }

    public bool RemoveChild(Node child)
    {
        if (children_ == null) return false;
        int index = children_.IndexOf(child);
        if (index < 0) return false;

        RemoveChildAtIndex(index);
        return true;
    }

    public void RemoveChild(int index)
    {
        RemoveChildAtIndex(index);
    }

    private void RemoveChildAtIndex(int index)
    {
        var child = children_![index];
        children_.RemoveAt(index);
        child.owner_ = null;

        if (child.style_.Display == Display.Contents)
        {
            contentsChildrenCount_--;
        }

        MarkDirtyAndPropagate();
    }

    public void ReplaceChild(Node oldChild, Node newChild)
    {
        if (children_ == null) return;
        int index = children_.IndexOf(oldChild);
        if (index < 0) return;

        // Remove old
        oldChild.owner_ = null;

        // Insert new
        children_[index] = newChild;
        newChild.owner_ = this;
    }

    public void ReplaceChild(Node child, int index)
    {
        var oldChild = children_![index];
        oldChild.owner_ = null;
        children_[index] = child;
        child.owner_ = this;
    }

    public void RemoveAllChildren()
    {
        if (children_ != null)
        {
            foreach (var child in children_)
            {
                child.owner_ = null;
            }
            children_.Clear();
        }
        contentsChildrenCount_ = 0;
        MarkDirtyAndPropagate();
    }

    public void SetChildren(List<Node> newChildren)
    {
        // Clear existing
        if (children_ != null)
        {
            foreach (var child in children_)
            {
                child.owner_ = null;
            }
            children_.Clear();
        }
        contentsChildrenCount_ = 0;

        // Add new
        foreach (var child in newChildren)
        {
            Children.Add(child);
            child.owner_ = this;

            if (child.style_.Display == Display.Contents)
            {
                contentsChildrenCount_++;
            }
        }

        MarkDirtyAndPropagate();
    }

    public LayoutableChildren GetLayoutableChildren() => new LayoutableChildren(this);

    // --- Measure / Baseline / Dirtied ---

    public void SetMeasureFunc(MeasureFunc? func)
    {
        if (func != null && (children_?.Count ?? 0) > 0)
        {
            throw new InvalidOperationException(
                "Cannot set measure function: Nodes with children cannot have measure functions.");
        }

        measureFunc_ = func;

        // Setting a measure func makes the node a leaf, so mark dirty
        if (func != null)
        {
            nodeType_ = NodeType.Text;
        }
        else
        {
            nodeType_ = NodeType.Default;
        }
    }

    public void SetBaselineFunc(BaselineFunc? func)
    {
        baselineFunc_ = func;
    }

    public void SetDirtiedFunc(DirtiedFunc? func)
    {
        dirtiedFunc_ = func;
    }

    public MeasureOutput Measure(float width, MeasureMode widthMode, float height, MeasureMode heightMode)
    {
        if (measureFunc_ == null)
        {
            throw new InvalidOperationException("No measure function set on this node.");
        }
        return measureFunc_(this, width, widthMode, height, heightMode);
    }

    public float Baseline(float width, float height)
    {
        if (baselineFunc_ == null)
        {
            throw new InvalidOperationException("No baseline function set on this node.");
        }
        return baselineFunc_(this, width, height);
    }

    // --- Dirty propagation ---

    public void MarkDirtyAndPropagate()
    {
        if (!isDirty_)
        {
            isDirty_ = true;
            layout_.ComputedFlexBasis = new FloatOptional();

            // Propagate upward
            owner_?.MarkDirtyAndPropagate();
        }

        // If this is the root (no owner) and has a dirtied callback, call it
        if (owner_ == null && dirtiedFunc_ != null)
        {
            dirtiedFunc_(this);
        }
    }

    public void SetHasNewLayout(bool value) => hasNewLayout_ = value;

    // --- Flex resolution ---

    public float ResolveFlexGrow()
    {
        // If flexGrow is explicitly set, use it
        float flexGrow = style_.FlexGrow;
        if (!float.IsNaN(flexGrow))
        {
            return flexGrow;
        }

        // If flex is set and positive, flexGrow = 1
        var flex = style_.Flex;
        if (flex.IsDefined && flex.Unwrap() > 0f)
        {
            return 1f;
        }

        return 0f;
    }

    public float ResolveFlexShrink()
    {
        // If flexShrink is explicitly set, use it
        float flexShrink = style_.FlexShrink;
        if (!float.IsNaN(flexShrink))
        {
            return flexShrink;
        }

        // If flex is set and negative, flexShrink = -flex
        var flex = style_.Flex;
        if (flex.IsDefined && flex.Unwrap() < 0f)
        {
            return -flex.Unwrap();
        }

        return 0f;
    }

    public bool IsNodeFlexible()
    {
        return (style_.PositionType != PositionType.Absolute) &&
               (ResolveFlexGrow() != 0f || ResolveFlexShrink() != 0f);
    }

    // --- Direction resolution ---

    public Direction ResolveDirection(Direction ownerDirection)
    {
        if (style_.Direction == Direction.Inherit)
        {
            return ownerDirection == Direction.Inherit ? Direction.LTR : ownerDirection;
        }
        return style_.Direction;
    }

    // --- Edge property resolution ---
    // These methods resolve style properties for a given flex axis, using the
    // layout direction for logical-to-physical mapping.

    public FloatOptional GetLeadingPosition(FlexDirection axis, float axisSize)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexStartPosition(axis, direction);
        return styleValue.IsUndefined ? new FloatOptional() : styleValue.Resolve(axisSize);
    }

    public FloatOptional GetTrailingPosition(FlexDirection axis, float axisSize)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexEndPosition(axis, direction);
        return styleValue.IsUndefined ? new FloatOptional() : styleValue.Resolve(axisSize);
    }

    public float GetLeadingMargin(FlexDirection axis, float widthSize)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexStartMargin(axis, direction);
        return ResolveMarginOrPadding(styleValue, widthSize);
    }

    public float GetTrailingMargin(FlexDirection axis, float widthSize)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexEndMargin(axis, direction);
        return ResolveMarginOrPadding(styleValue, widthSize);
    }

    public float GetLeadingBorder(FlexDirection axis)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexStartBorder(axis, direction);
        var resolved = styleValue.Resolve(0f);
        return Math.Max(resolved.UnwrapOr(0f), 0f);
    }

    public float GetTrailingBorder(FlexDirection axis)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexEndBorder(axis, direction);
        var resolved = styleValue.Resolve(0f);
        return Math.Max(resolved.UnwrapOr(0f), 0f);
    }

    public float GetLeadingPadding(FlexDirection axis, float widthSize)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexStartPadding(axis, direction);
        return Math.Max(ResolveMarginOrPadding(styleValue, widthSize), 0f);
    }

    public float GetTrailingPadding(FlexDirection axis, float widthSize)
    {
        var direction = layout_.Direction;
        var styleValue = style_.ComputeFlexEndPadding(axis, direction);
        return Math.Max(ResolveMarginOrPadding(styleValue, widthSize), 0f);
    }

    public float GetLeadingPaddingAndBorder(FlexDirection axis, float widthSize)
    {
        return GetLeadingPadding(axis, widthSize) + GetLeadingBorder(axis);
    }

    public float GetTrailingPaddingAndBorder(FlexDirection axis, float widthSize)
    {
        return GetTrailingPadding(axis, widthSize) + GetTrailingBorder(axis);
    }

    /// <summary>
    /// Resolves a margin or padding StyleLength value against a reference width.
    /// Returns 0 if undefined or auto.
    /// </summary>
    private static float ResolveMarginOrPadding(StyleLength value, float widthSize)
    {
        if (value.IsUndefined || value.IsAuto)
            return 0f;

        var resolved = value.Resolve(widthSize);
        return resolved.UnwrapOr(0f);
    }

    // --- Dimension helpers ---

    public float DimensionWithMargin(FlexDirection axis, float widthSize)
    {
        return layout_.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis)) +
               GetLeadingMargin(axis, widthSize) +
               GetTrailingMargin(axis, widthSize);
    }

    public bool IsLayoutDimensionDefined(FlexDirection axis)
    {
        float value = layout_.GetMeasuredDimension(FlexDirectionUtils.Dimension(axis));
        return !float.IsNaN(value) && value >= 0f;
    }

    public bool HasErrata(Errata errata) => config_.HasErrata(errata);

    // --- Relative position ---

    public float RelativePosition(FlexDirection axis, Direction direction, float axisSize)
    {
        if (style_.PositionType == PositionType.Static)
        {
            return 0f;
        }

        if (style_.IsInlineStartPositionDefined(axis, direction) &&
            !style_.IsInlineStartPositionAuto(axis, direction))
        {
            return style_.ComputeInlineStartPosition(axis, direction, axisSize);
        }

        return -1 * style_.ComputeInlineEndPosition(axis, direction, axisSize);
    }

    // --- Layout setters (convenience wrappers for layout_) ---

    public void SetLayoutLastOwnerDirection(Direction direction) =>
        layout_.LastOwnerDirection = direction;

    public void SetLayoutComputedFlexBasis(FloatOptional value) =>
        layout_.ComputedFlexBasis = value;

    public void SetLayoutComputedFlexBasisGeneration(uint generation) =>
        layout_.ComputedFlexBasisGeneration = generation;

    public void SetLayoutMeasuredDimension(float value, Dimension dimension) =>
        layout_.SetMeasuredDimension(dimension, value);

    public void SetLayoutHadOverflow(bool value) =>
        layout_.HadOverflow = value;

    public void SetLayoutDimension(float value, Dimension dimension) =>
        layout_.SetDimension(dimension, value);

    public void SetLayoutDirection(Direction direction) =>
        layout_.Direction = direction;

    public void SetLayoutMargin(float value, PhysicalEdge edge) =>
        layout_.SetMargin(edge, value);

    public void SetLayoutBorder(float value, PhysicalEdge edge) =>
        layout_.SetBorder(edge, value);

    public void SetLayoutPadding(float value, PhysicalEdge edge) =>
        layout_.SetPadding(edge, value);

    public void SetLayoutPosition(float value, PhysicalEdge edge) =>
        layout_.SetPosition(edge, value);

    // --- Processed dimensions & definite length ---

    public StyleSizeLength GetProcessedDimension(Dimension dimension) =>
        dimension == Dimension.Width ? processedDimensionWidth_ : processedDimensionHeight_;

    private void SetProcessedDimension(Dimension dimension, StyleSizeLength value)
    {
        if (dimension == Dimension.Width) processedDimensionWidth_ = value;
        else processedDimensionHeight_ = value;
    }

    public void ProcessDimensions()
    {
        for (int i = 0; i < 2; i++)
        {
            var dimension = (Dimension)i;
            var maxDim = style_.GetMaxDimension(dimension);
            var minDim = style_.GetMinDimension(dimension);
            if (maxDim.IsDefined && maxDim.InexactEquals(minDim))
            {
                SetProcessedDimension(dimension, maxDim);
            }
            else
            {
                SetProcessedDimension(dimension, style_.GetDimension(dimension));
            }
        }
    }

    public bool HasDefiniteLength(Dimension dimension, float ownerSize)
    {
        var usedValue = GetProcessedDimension(dimension).Resolve(ownerSize);
        return usedValue.IsDefined && usedValue.Unwrap() >= 0f;
    }

    public FloatOptional GetResolvedDimension(Direction direction, Dimension dimension, float referenceLength, float ownerWidth)
    {
        var value = GetProcessedDimension(dimension).Resolve(referenceLength);
        if (style_.BoxSizing == BoxSizing.BorderBox)
            return value;

        var paddingAndBorder = new FloatOptional(
            style_.ComputePaddingAndBorderForDimension(direction, dimension, ownerWidth));
        if (value.IsDefined)
            return new FloatOptional(value.Unwrap() + (paddingAndBorder.IsDefined ? paddingAndBorder.Unwrap() : 0f));
        return value;
    }

    public StyleSizeLength ProcessFlexBasis()
    {
        var flexBasis = style_.FlexBasis;
        // If flex basis is auto, use the dimension of the main axis
        if (flexBasis.IsAuto || flexBasis.IsUndefined)
        {
            var flex = style_.Flex;
            if (flex.IsDefined)
            {
                if (flex.Unwrap() > 0f) return StyleSizeLength.Points(0f);
                if (flex.Unwrap() == 0f) return StyleSizeLength.Percent(0f);
            }
            return StyleSizeLength.Auto();
        }
        return flexBasis;
    }

    public FloatOptional ResolveFlexBasis(Direction direction, FlexDirection flexDirection, float referenceLength, float ownerWidth)
    {
        var flexBasis = ProcessFlexBasis();
        if (flexBasis.IsAuto || flexBasis.IsUndefined)
            return new FloatOptional();

        var value = flexBasis.Resolve(referenceLength);
        if (value.IsUndefined) return value;

        if (style_.BoxSizing == BoxSizing.BorderBox) return value;

        var dim = FlexDirectionUtils.Dimension(flexDirection);
        var paddingAndBorder = new FloatOptional(
            style_.ComputePaddingAndBorderForDimension(direction, dim, ownerWidth));
        return new FloatOptional(value.Unwrap() + (paddingAndBorder.IsDefined ? paddingAndBorder.Unwrap() : 0f));
    }

    public void SetPosition(Direction direction, float ownerWidth, float ownerHeight)
    {
        // Root nodes should be always laid out as LTR, so we don't return negative values
        Direction directionRespectingRoot = owner_ != null ? direction : Direction.LTR;
        var mainAxis = FlexDirectionUtils.ResolveDirection(style_.FlexDirection, directionRespectingRoot);
        var crossAxis = FlexDirectionUtils.ResolveCrossDirection(mainAxis, directionRespectingRoot);

        var mainAxisOwnerSize = FlexDirectionUtils.IsRow(mainAxis) ? ownerWidth : ownerHeight;
        var crossAxisOwnerSize = FlexDirectionUtils.IsRow(mainAxis) ? ownerHeight : ownerWidth;

        float relativePositionMain = RelativePosition(mainAxis, directionRespectingRoot, mainAxisOwnerSize);
        float relativePositionCross = RelativePosition(crossAxis, directionRespectingRoot, crossAxisOwnerSize);

        var mainAxisLeadingEdge = FlexDirectionUtils.InlineStartPhysicalEdge(mainAxis, direction);
        var mainAxisTrailingEdge = FlexDirectionUtils.InlineEndPhysicalEdge(mainAxis, direction);
        var crossAxisLeadingEdge = FlexDirectionUtils.InlineStartPhysicalEdge(crossAxis, direction);
        var crossAxisTrailingEdge = FlexDirectionUtils.InlineEndPhysicalEdge(crossAxis, direction);

        layout_.SetPosition(mainAxisLeadingEdge,
            style_.ComputeInlineStartMarginFloat(mainAxis, direction, ownerWidth) + relativePositionMain);
        layout_.SetPosition(mainAxisTrailingEdge,
            style_.ComputeInlineEndMarginFloat(mainAxis, direction, ownerWidth) + relativePositionMain);
        layout_.SetPosition(crossAxisLeadingEdge,
            style_.ComputeInlineStartMarginFloat(crossAxis, direction, ownerWidth) + relativePositionCross);
        layout_.SetPosition(crossAxisTrailingEdge,
            style_.ComputeInlineEndMarginFloat(crossAxis, direction, ownerWidth) + relativePositionCross);
    }

    public int GetLayoutChildCount()
    {
        if (contentsChildrenCount_ == 0) return children_?.Count ?? 0;
        int count = 0;
        foreach (var _ in GetLayoutableChildren()) count++;
        return count;
    }

    public void SetDirty(bool dirty)
    {
        isDirty_ = dirty;
    }

    // --- Reset ---

    /// <summary>
    /// Resets all fields for pool reuse, then re-initializes with the given config.
    /// Used by NodePool to recycle nodes.
    /// </summary>
    public void Reset(Config config)
    {
        Clear();
        config_ = config;
        if (config.UseWebDefaults)
        {
            style_.FlexDirection = FlexDirection.Row;
            style_.AlignContent = Align.Stretch;
        }
    }

    /// <summary>
    /// Resets all fields for pool reuse.
    /// </summary>
    public void Clear()
    {
        // Clear children
        if (children_ != null)
        {
            foreach (var child in children_)
            {
                child.owner_ = null;
            }
            children_ = null;
        }
        contentsChildrenCount_ = 0;

        // Reset fields
        style_ = new Style();
        layout_ = new LayoutResults();
        owner_ = null;
        hasNewLayout_ = true;
        isDirty_ = true;
        isReferenceBaseline_ = false;
        alwaysFormsContainingBlock_ = false;
        nodeType_ = NodeType.Default;
        measureFunc_ = null;
        baselineFunc_ = null;
        dirtiedFunc_ = null;
        lineIndex_ = 0;
    }
}
