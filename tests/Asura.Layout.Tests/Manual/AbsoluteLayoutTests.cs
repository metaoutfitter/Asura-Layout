using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Style;
using Asura.Layout;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class AbsoluteLayoutTests
{
    [Fact]
    public void AbsoluteLayout_ClassExists()
    {
        Assert.NotNull(typeof(AbsoluteLayoutAlgorithm));
    }

    [Fact]
    public void LayoutAbsoluteChild_ViaFullLayout_SetsPosition()
    {
        var parent = AsuraNode.Create(new AsuraConfig());
        parent.FlexDirection = FlexDirection.Row;
        parent.Width = 200;
        parent.Height = 200;

        var child = AsuraNode.Create(new AsuraConfig());
        child.PositionType = PositionType.Absolute;
        child.Width = 50;
        child.Height = 50;
        child.Internal.Style.SetPosition(Edge.Left, StyleLength.Points(10));
        child.Internal.Style.SetPosition(Edge.Top, StyleLength.Points(20));
        parent.Add(child);

        parent.CalculateLayout();

        Assert.Equal(10f, child.Layout.Left);
        Assert.Equal(20f, child.Layout.Top);
        Assert.Equal(50f, child.Layout.Width);
        Assert.Equal(50f, child.Layout.Height);
    }

    [Fact]
    public void LayoutAbsoluteChild_WithBothInsets_ComputesDimensionFromInsets()
    {
        var parent = AsuraNode.Create(new AsuraConfig());
        parent.FlexDirection = FlexDirection.Row;
        parent.Width = 200;
        parent.Height = 200;

        var child = AsuraNode.Create(new AsuraConfig());
        child.PositionType = PositionType.Absolute;
        child.Internal.Style.SetPosition(Edge.Left, StyleLength.Points(10));
        child.Internal.Style.SetPosition(Edge.Right, StyleLength.Points(20));
        child.Height = 50;
        parent.Add(child);

        parent.CalculateLayout();

        Assert.Equal(170f, child.Layout.Width);
        Assert.Equal(10f, child.Layout.Left);
    }
}
