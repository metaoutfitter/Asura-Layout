using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Numeric;
using Asura.Layout.Core.Style;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class FlexLineTests
{
    [Fact]
    public void SingleLine_AllChildrenFit()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        for (int i = 0; i < 3; i++)
        {
            var child = new Node(config);
            child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
            child.SetLayoutComputedFlexBasis(new FloatOptional(50f));
            parent.InsertChild(child, i);
        }

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Row, 200f, 0);

        Assert.Equal(3, line.ItemsInFlow.Count);
    }

    [Fact]
    public void CountsAutoMargins()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        var child = new Node(config);
        child.Style.SetMargin(Edge.Left, StyleLength.Auto());
        child.Style.SetMargin(Edge.Right, StyleLength.Auto());
        child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        child.SetLayoutComputedFlexBasis(new FloatOptional(50f));
        parent.InsertChild(child, 0);

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Row, 200f, 0);

        Assert.Equal(2, line.NumberOfAutoMargins);
    }

    [Fact]
    public void AccumulatesFlexGrowFactors()
    {
        var config = new Config();
        var parent = new Node(config);

        var child1 = new Node(config);
        child1.Style.FlexGrow = 1f;
        parent.InsertChild(child1, 0);

        var child2 = new Node(config);
        child2.Style.FlexGrow = 2f;
        parent.InsertChild(child2, 1);

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Column, float.NaN, 0);

        Assert.Equal(3f, line.Layout.TotalFlexGrowFactors);
    }

    [Fact]
    public void SkipsAbsolutePositionedChildren()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        var child1 = new Node(config);
        child1.SetLayoutComputedFlexBasis(new FloatOptional(50f));
        parent.InsertChild(child1, 0);

        var absChild = new Node(config);
        absChild.Style.PositionType = PositionType.Absolute;
        absChild.SetLayoutComputedFlexBasis(new FloatOptional(50f));
        parent.InsertChild(absChild, 1);

        var child2 = new Node(config);
        child2.SetLayoutComputedFlexBasis(new FloatOptional(50f));
        parent.InsertChild(child2, 2);

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Row, 300f, 0);

        Assert.Equal(2, line.ItemsInFlow.Count);
    }

    [Fact]
    public void WrapsWhenExceedingAvailableSpace()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;
        parent.Style.FlexWrap = Wrap.Wrap;

        for (int i = 0; i < 3; i++)
        {
            var child = new Node(config);
            child.SetLayoutComputedFlexBasis(new FloatOptional(100f));
            parent.InsertChild(child, i);
        }

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Row, 250f, 0);

        // Only 2 children fit (100+100=200 < 250, but 100+100+100=300 > 250)
        Assert.Equal(2, line.ItemsInFlow.Count);
        Assert.Equal(200f, line.SizeConsumed);
    }

    [Fact]
    public void StartIndex_SkipsEarlierChildren()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        for (int i = 0; i < 4; i++)
        {
            var child = new Node(config);
            child.SetLayoutComputedFlexBasis(new FloatOptional(50f));
            parent.InsertChild(child, i);
        }

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Row, 300f, 2);

        Assert.Equal(2, line.ItemsInFlow.Count);
    }

    [Fact]
    public void AccumulatesFlexShrinkScaledFactors()
    {
        var config = new Config();
        var parent = new Node(config);

        var child1 = new Node(config);
        child1.Style.FlexShrink = 1f;
        child1.SetLayoutComputedFlexBasis(new FloatOptional(100f));
        parent.InsertChild(child1, 0);

        var child2 = new Node(config);
        child2.Style.FlexShrink = 2f;
        child2.SetLayoutComputedFlexBasis(new FloatOptional(50f));
        parent.InsertChild(child2, 1);

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Column, float.NaN, 0);

        // -(1*100) + -(2*50) = -200 (stored as negative, matching Yoga C++ convention)
        Assert.Equal(-200f, line.Layout.TotalFlexShrinkScaledFactors);
    }

    [Fact]
    public void EmptyParent_ReturnsEmptyLine()
    {
        var config = new Config();
        var parent = new Node(config);

        var line = FlexLineCalculator.CalculateFlexLine(parent, FlexDirection.Row, 200f, 0);

        Assert.Empty(line.ItemsInFlow);
        Assert.Equal(0f, line.SizeConsumed);
        Assert.Equal(0, line.NumberOfAutoMargins);
    }
}
