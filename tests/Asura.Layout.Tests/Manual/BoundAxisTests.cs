using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Numeric;
using Asura.Layout.Core.Style;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class BoundAxisTests
{
    [Fact]
    public void BoundAxisWithinMinAndMax_ClampsToMax()
    {
        var config = new Config();
        var node = new Node(config);
        node.Style.SetMaxDimension(Dimension.Width, StyleSizeLength.Points(50));
        var result = BoundAxisUtils.BoundAxisWithinMinAndMax(
            node, FlexDirection.Row, new FloatOptional(100f), 200f);
        Assert.True(result.IsDefined);
        Assert.Equal(50f, result.Unwrap());
    }

    [Fact]
    public void BoundAxisWithinMinAndMax_ClampsToMin()
    {
        var config = new Config();
        var node = new Node(config);
        node.Style.SetMinDimension(Dimension.Width, StyleSizeLength.Points(50));
        var result = BoundAxisUtils.BoundAxisWithinMinAndMax(
            node, FlexDirection.Row, new FloatOptional(10f), 200f);
        Assert.True(result.IsDefined);
        Assert.Equal(50f, result.Unwrap());
    }

    [Fact]
    public void BoundAxis_EnsuresMinPaddingAndBorder()
    {
        var config = new Config();
        var node = new Node(config);
        node.Style.SetPadding(Edge.Left, StyleLength.Points(10f));
        node.Style.SetPadding(Edge.Right, StyleLength.Points(10f));
        // BoundAxis should ensure result >= leading + trailing padding+border
        var result = BoundAxisUtils.BoundAxis(node, FlexDirection.Row, 5f, 200f, 200f);
        Assert.True(result >= 20f); // at least padding
    }
}

public class AlignUtilsTests
{
    [Fact]
    public void ResolveChildAlignment_Auto_FallsBackToParent()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.AlignItems = Align.Center;
        var child = new Node(config);
        child.Style.AlignSelf = Align.Auto;
        parent.InsertChild(child, 0);
        Assert.Equal(Align.Center, AlignUtils.ResolveChildAlignment(parent, child));
    }

    [Fact]
    public void ResolveChildAlignment_ExplicitSelf_UsesChild()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.AlignItems = Align.Center;
        var child = new Node(config);
        child.Style.AlignSelf = Align.FlexEnd;
        parent.InsertChild(child, 0);
        Assert.Equal(Align.FlexEnd, AlignUtils.ResolveChildAlignment(parent, child));
    }
}
