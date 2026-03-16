using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Style;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class CalculateLayoutTests
{
    [Fact]
    public void SingleNode_FixedSize()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(100));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(0f, root.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(0f, root.Layout.GetPosition(PhysicalEdge.Top));
        Assert.Equal(100f, root.Layout.GetDimension(Dimension.Width));
        Assert.Equal(200f, root.Layout.GetDimension(Dimension.Height));
    }

    [Fact]
    public void Column_TwoChildren_StackVertically()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.FlexDirection = FlexDirection.Column;
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(100));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        var child0 = new Node(config);
        child0.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child0, 0);

        var child1 = new Node(config);
        child1.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child1, 1);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(0f, child0.Layout.GetPosition(PhysicalEdge.Top));
        Assert.Equal(50f, child1.Layout.GetPosition(PhysicalEdge.Top));
        // Children should stretch to fill width
        Assert.Equal(100f, child0.Layout.GetDimension(Dimension.Width));
    }

    [Fact]
    public void Row_TwoChildren_StackHorizontally()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.FlexDirection = FlexDirection.Row;
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(200));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(100));

        var child0 = new Node(config);
        child0.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        root.InsertChild(child0, 0);

        var child1 = new Node(config);
        child1.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        root.InsertChild(child1, 1);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(0f, child0.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(50f, child1.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(100f, child0.Layout.GetDimension(Dimension.Height)); // stretch
    }

    [Fact]
    public void FlexGrow_DistributesSpace()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(300));
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(100));

        var child0 = new Node(config);
        child0.Style.FlexGrow = 1;
        root.InsertChild(child0, 0);

        var child1 = new Node(config);
        child1.Style.FlexGrow = 2;
        root.InsertChild(child1, 1);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(100f, child0.Layout.GetDimension(Dimension.Height));
        Assert.Equal(200f, child1.Layout.GetDimension(Dimension.Height));
    }

    [Fact]
    public void FlexShrink_ShrinksBeyondBasis()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(100));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(100));

        var child0 = new Node(config);
        child0.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(80));
        child0.Style.FlexShrink = 1;
        root.InsertChild(child0, 0);

        var child1 = new Node(config);
        child1.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(80));
        child1.Style.FlexShrink = 1;
        root.InsertChild(child1, 1);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        // Each child should be 50 (shrunk equally from 80)
        Assert.Equal(50f, child0.Layout.GetDimension(Dimension.Height));
        Assert.Equal(50f, child1.Layout.GetDimension(Dimension.Height));
    }

    [Fact]
    public void Padding_AffectsChildPosition()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(200));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));
        root.Style.SetPadding(Edge.All, StyleLength.Points(10));

        var child = new Node(config);
        child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child, 0);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(10f, child.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(10f, child.Layout.GetPosition(PhysicalEdge.Top));
    }

    [Fact]
    public void JustifyContent_Center()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.FlexDirection = FlexDirection.Column;
        root.Style.JustifyContent = Justify.Center;
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(100));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        var child = new Node(config);
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child, 0);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(75f, child.Layout.GetPosition(PhysicalEdge.Top));
    }

    [Fact]
    public void MeasureFunc_CalledForLeafNodes()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(200));

        var leaf = new Node(config);
        leaf.SetMeasureFunc((node, w, wMode, h, hMode) => new MeasureOutput(50, 30));
        root.InsertChild(leaf, 0);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        // The leaf is in a column container with stretch alignment (default),
        // so width stretches to fill parent. Height comes from measure.
        Assert.Equal(200f, leaf.Layout.GetDimension(Dimension.Width));
        Assert.Equal(30f, leaf.Layout.GetDimension(Dimension.Height));
    }

    [Fact]
    public void AbsolutePosition_WithInsets()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(200));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        var child = new Node(config);
        child.Style.PositionType = PositionType.Absolute;
        child.Style.SetPosition(Edge.Left, StyleLength.Points(10));
        child.Style.SetPosition(Edge.Top, StyleLength.Points(20));
        child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child, 0);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(10f, child.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(20f, child.Layout.GetPosition(PhysicalEdge.Top));
    }

    [Fact]
    public void PercentWidth_ResolvesAgainstParent()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(200));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        var child = new Node(config);
        child.Style.SetDimension(Dimension.Width, StyleSizeLength.Percent(50));
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child, 0);

        LayoutAlgorithm.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(100f, child.Layout.GetDimension(Dimension.Width));
    }
}
