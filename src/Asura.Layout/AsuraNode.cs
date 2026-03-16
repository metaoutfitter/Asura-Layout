using System;
using System.Collections.Generic;

namespace Asura.Layout;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Style;
using Asura.Layout.Core.Numeric;

public sealed class AsuraNode : IDisposable
{
    internal Node Internal { get; }
    private readonly AsuraConfig _config;
    private List<AsuraNode>? _children;
    private List<AsuraNode> ChildrenList => _children ??= new();
    private bool _disposed;
    private MeasureFunction _publicMeasureFunc;
    private MeasureFunc _cachedInternalMeasureFunc;

    private AsuraNode(AsuraConfig config, Node node)
    {
        _config = config;
        Internal = node;
    }

    public static AsuraNode Create(AsuraConfig config)
    {
        var node = config.Pool.Rent(config.Internal);
        return new AsuraNode(config, node);
    }

    // === Style Properties ===
    public FlexDirection FlexDirection
    {
        get => Internal.Style.FlexDirection;
        set => Internal.Style.FlexDirection = value;
    }
    public Justify JustifyContent
    {
        get => Internal.Style.JustifyContent;
        set => Internal.Style.JustifyContent = value;
    }
    public Align AlignItems
    {
        get => Internal.Style.AlignItems;
        set => Internal.Style.AlignItems = value;
    }
    public Align AlignSelf
    {
        get => Internal.Style.AlignSelf;
        set => Internal.Style.AlignSelf = value;
    }
    public Align AlignContent
    {
        get => Internal.Style.AlignContent;
        set => Internal.Style.AlignContent = value;
    }
    public Wrap FlexWrap
    {
        get => Internal.Style.FlexWrap;
        set => Internal.Style.FlexWrap = value;
    }
    public Overflow Overflow
    {
        get => Internal.Style.Overflow;
        set => Internal.Style.Overflow = value;
    }
    public Display Display
    {
        get => Internal.Style.Display;
        set => Internal.Style.Display = value;
    }
    public PositionType PositionType
    {
        get => Internal.Style.PositionType;
        set => Internal.Style.PositionType = value;
    }
    public Direction Direction
    {
        get => Internal.Style.Direction;
        set => Internal.Style.Direction = value;
    }
    public BoxSizing BoxSizing
    {
        get => Internal.Style.BoxSizing;
        set => Internal.Style.BoxSizing = value;
    }

    public float FlexGrow
    {
        get => Internal.Style.FlexGrow;
        set => Internal.Style.FlexGrow = value;
    }
    public float FlexShrink
    {
        get => Internal.Style.FlexShrink;
        set => Internal.Style.FlexShrink = value;
    }
    public LayoutValue FlexBasis
    {
        get => ToLayoutValue(Internal.Style.FlexBasis);
        set => Internal.Style.FlexBasis = ToStyleSizeLength(value);
    }

    // Dimension properties with implicit float conversion
    public LayoutValue Width
    {
        get => ToLayoutValue(Internal.Style.GetDimension(Dimension.Width));
        set => Internal.Style.SetDimension(Dimension.Width, ToStyleSizeLength(value));
    }
    public LayoutValue Height
    {
        get => ToLayoutValue(Internal.Style.GetDimension(Dimension.Height));
        set => Internal.Style.SetDimension(Dimension.Height, ToStyleSizeLength(value));
    }
    public LayoutValue MinWidth
    {
        get => ToLayoutValue(Internal.Style.GetMinDimension(Dimension.Width));
        set => Internal.Style.SetMinDimension(Dimension.Width, ToStyleSizeLength(value));
    }
    public LayoutValue MinHeight
    {
        get => ToLayoutValue(Internal.Style.GetMinDimension(Dimension.Height));
        set => Internal.Style.SetMinDimension(Dimension.Height, ToStyleSizeLength(value));
    }
    public LayoutValue MaxWidth
    {
        get => ToLayoutValue(Internal.Style.GetMaxDimension(Dimension.Width));
        set => Internal.Style.SetMaxDimension(Dimension.Width, ToStyleSizeLength(value));
    }
    public LayoutValue MaxHeight
    {
        get => ToLayoutValue(Internal.Style.GetMaxDimension(Dimension.Height));
        set => Internal.Style.SetMaxDimension(Dimension.Height, ToStyleSizeLength(value));
    }

    // Edge properties
    public Edges Margin
    {
        set => ApplyEdges(value, Internal.Style.SetMargin);
    }
    public Edges Padding
    {
        set => ApplyEdges(value, Internal.Style.SetPadding);
    }
    public Edges Border
    {
        set => ApplyEdges(value, Internal.Style.SetBorder);
    }
    public Edges Position
    {
        set => ApplyEdges(value, Internal.Style.SetPosition);
    }

    public float Gap
    {
        set { Internal.Style.SetGap(Gutter.All, StyleLength.Points(value)); }
    }
    public float RowGap
    {
        set { Internal.Style.SetGap(Gutter.Row, StyleLength.Points(value)); }
    }
    public float ColumnGap
    {
        set { Internal.Style.SetGap(Gutter.Column, StyleLength.Points(value)); }
    }

    public float AspectRatio
    {
        get => Internal.Style.AspectRatio.UnwrapOr(float.NaN);
        set => Internal.Style.AspectRatio = new FloatOptional(value);
    }

    // === Tree Operations ===
    public void Add(AsuraNode child)
    {
        Internal.InsertChild(child.Internal, Internal.ChildCount);
        ChildrenList.Add(child);
    }

    public void Insert(int index, AsuraNode child)
    {
        Internal.InsertChild(child.Internal, index);
        ChildrenList.Insert(index, child);
    }

    public void Remove(AsuraNode child)
    {
        Internal.RemoveChild(child.Internal);
        _children?.Remove(child);
    }

    public AsuraNode this[int index] => _children![index];
    public int ChildCount => _children?.Count ?? 0;

    // === Measure / Callbacks ===
    public void SetMeasureFunc(MeasureFunction func)
    {
        _publicMeasureFunc = func;
        _cachedInternalMeasureFunc ??= (node, w, wMode, h, hMode) =>
        {
            var result = _publicMeasureFunc(this, w, wMode, h, hMode);
            return new MeasureOutput(result.Width, result.Height);
        };
        Internal.SetMeasureFunc(_cachedInternalMeasureFunc);
    }

    public void SetBaselineFunc(BaselineFunction func)
    {
        Internal.SetBaselineFunc((node, w, h) => func(this, w, h));
    }

    public void SetDirtiedFunc(DirtiedFunction func)
    {
        Internal.SetDirtiedFunc(node => func(this));
    }

    // === Layout ===
    public void CalculateLayout(float width = float.NaN, float height = float.NaN, Direction direction = Direction.LTR)
    {
        LayoutAlgorithm.Calculate(Internal, width, height, direction);
    }

    public LayoutResult Layout => new LayoutResult
    {
        Left = Internal.Layout.GetPosition(PhysicalEdge.Left),
        Top = Internal.Layout.GetPosition(PhysicalEdge.Top),
        Width = Internal.Layout.GetDimension(Dimension.Width),
        Height = Internal.Layout.GetDimension(Dimension.Height),
    };

    // === Cleanup ===
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        // Detach children from the internal node first so that
        // Clear() on this node won't touch already-pooled child nodes.
        Internal.RemoveAllChildren();
        if (_children != null)
        {
            foreach (var child in _children)
                child.Dispose();
            _children = null;
        }
        _config.Pool.Return(Internal);
    }

    // === Internal Helpers ===
    private static void ApplyEdges(Edges edges, Action<Edge, StyleLength> setter)
    {
        if (edges.Values == null) return;
        for (int i = 0; i < edges.Values.Length && i < 9; i++)
        {
            var v = edges.Values[i];
            if (!v.IsUndefined)
                setter((Edge)i, ToStyleLength(v));
        }
    }

    private static StyleLength ToStyleLength(LayoutValue v) => v.Unit switch
    {
        LayoutUnit.Point => StyleLength.Points(v.Value),
        LayoutUnit.Percent => StyleLength.Percent(v.Value),
        LayoutUnit.Auto => StyleLength.Auto(),
        _ => StyleLength.Undefined(),
    };

    private static StyleSizeLength ToStyleSizeLength(LayoutValue v) => v.Unit switch
    {
        LayoutUnit.Point => StyleSizeLength.Points(v.Value),
        LayoutUnit.Percent => StyleSizeLength.Percent(v.Value),
        LayoutUnit.Auto => StyleSizeLength.Auto(),
        LayoutUnit.MaxContent => StyleSizeLength.MaxContent(),
        LayoutUnit.FitContent => StyleSizeLength.FitContent(),
        LayoutUnit.Stretch => StyleSizeLength.Stretch(),
        _ => StyleSizeLength.Undefined(),
    };

    private static LayoutValue ToLayoutValue(StyleSizeLength ssl)
    {
        if (ssl.IsUndefined) return LayoutValue.Undefined;
        if (ssl.IsAuto) return LayoutValue.Auto;
        if (ssl.IsPoints) return LayoutValue.Point(ssl.Value.Unwrap());
        if (ssl.IsPercent) return LayoutValue.Percent(ssl.Value.Unwrap());
        if (ssl.IsMaxContent) return LayoutValue.MaxContent;
        if (ssl.IsFitContent) return LayoutValue.FitContent;
        if (ssl.IsStretch) return LayoutValue.Stretch;
        return LayoutValue.Undefined;
    }

    private static LayoutValue ToLayoutValue(StyleLength sl)
    {
        if (sl.IsUndefined) return LayoutValue.Undefined;
        if (sl.IsAuto) return LayoutValue.Auto;
        if (sl.IsPoints) return LayoutValue.Point(sl.Value.Unwrap());
        if (sl.IsPercent) return LayoutValue.Percent(sl.Value.Unwrap());
        return LayoutValue.Undefined;
    }
}
