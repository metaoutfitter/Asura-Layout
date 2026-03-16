using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class LayoutResultsTests
{
    [Fact]
    public void Default_DimensionsAreUndefined()
    {
        var lr = new LayoutResults();
        Assert.True(float.IsNaN(lr.GetDimension(Dimension.Width)));
        Assert.True(float.IsNaN(lr.GetDimension(Dimension.Height)));
    }

    [Fact]
    public void SetAndGet_Position()
    {
        var lr = new LayoutResults();
        lr.SetPosition(PhysicalEdge.Left, 10f);
        lr.SetPosition(PhysicalEdge.Top, 20f);
        Assert.Equal(10f, lr.GetPosition(PhysicalEdge.Left));
        Assert.Equal(20f, lr.GetPosition(PhysicalEdge.Top));
    }

    [Fact]
    public void SetAndGet_Dimensions()
    {
        var lr = new LayoutResults();
        lr.SetDimension(Dimension.Width, 100f);
        lr.SetDimension(Dimension.Height, 200f);
        Assert.Equal(100f, lr.GetDimension(Dimension.Width));
        Assert.Equal(200f, lr.GetDimension(Dimension.Height));
    }

    [Fact]
    public void SetAndGet_Margin()
    {
        var lr = new LayoutResults();
        lr.SetMargin(PhysicalEdge.Left, 5f);
        Assert.Equal(5f, lr.GetMargin(PhysicalEdge.Left));
    }

    [Fact]
    public void SetAndGet_Border()
    {
        var lr = new LayoutResults();
        lr.SetBorder(PhysicalEdge.Top, 2f);
        Assert.Equal(2f, lr.GetBorder(PhysicalEdge.Top));
    }

    [Fact]
    public void SetAndGet_Padding()
    {
        var lr = new LayoutResults();
        lr.SetPadding(PhysicalEdge.Right, 8f);
        Assert.Equal(8f, lr.GetPadding(PhysicalEdge.Right));
    }

    [Fact]
    public void Direction_DefaultIsInherit()
    {
        var lr = new LayoutResults();
        Assert.Equal(Direction.Inherit, lr.Direction);
    }

    [Fact]
    public void HadOverflow_DefaultIsFalse()
    {
        var lr = new LayoutResults();
        Assert.False(lr.HadOverflow);
    }

    [Fact]
    public void MeasuredDimensions()
    {
        var lr = new LayoutResults();
        lr.SetMeasuredDimension(Dimension.Width, 50f);
        Assert.Equal(50f, lr.GetMeasuredDimension(Dimension.Width));
    }
}

public class CachedMeasurementTests
{
    [Fact]
    public void Default_AllUndefined()
    {
        var cm = new CachedMeasurement();
        Assert.True(float.IsNaN(cm.AvailableWidth));
        Assert.True(float.IsNaN(cm.AvailableHeight));
        Assert.True(float.IsNaN(cm.ComputedWidth));
        Assert.True(float.IsNaN(cm.ComputedHeight));
    }
}
