using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Style;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class BaselineTests
{
    [Fact]
    public void IsBaselineLayout_WithBaselineChild_ReturnsTrue()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;
        parent.Style.AlignItems = Align.Baseline;
        var child = new Node(config);
        child.Style.AlignSelf = Align.Baseline;
        parent.InsertChild(child, 0);
        Assert.True(BaselineUtils.IsBaselineLayout(parent));
    }

    [Fact]
    public void IsBaselineLayout_NoBaselineChildren_ReturnsFalse()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;
        var child = new Node(config);
        parent.InsertChild(child, 0);
        Assert.False(BaselineUtils.IsBaselineLayout(parent));
    }

    [Fact]
    public void CalculateBaseline_WithBaselineFunc_UsesCallback()
    {
        var config = new Config();
        var node = new Node(config);
        node.Layout.SetDimension(Dimension.Width, 100f);
        node.Layout.SetDimension(Dimension.Height, 50f);
        node.SetBaselineFunc((n, w, h) => 30f);
        var baseline = BaselineUtils.CalculateBaseline(node);
        Assert.Equal(30f, baseline);
    }

    [Fact]
    public void CalculateBaseline_NoFunc_ReturnsHeight()
    {
        var config = new Config();
        var node = new Node(config);
        node.Layout.SetDimension(Dimension.Height, 80f);
        var baseline = BaselineUtils.CalculateBaseline(node);
        Assert.Equal(80f, baseline);
    }
}
