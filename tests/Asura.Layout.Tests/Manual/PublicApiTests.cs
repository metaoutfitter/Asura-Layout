using Xunit;
using Asura.Layout;
using Asura.Layout.Core.Enums;

namespace Asura.Layout.Tests.Manual;

public class PublicApiTests
{
    [Fact]
    public void SimpleLayout_SingleNode()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.Width = 100;
        root.Height = 200;

        root.CalculateLayout();

        Assert.Equal(0f, root.Layout.Left);
        Assert.Equal(0f, root.Layout.Top);
        Assert.Equal(100f, root.Layout.Width);
        Assert.Equal(200f, root.Layout.Height);
        root.Dispose();
    }

    [Fact]
    public void FlexColumn_WithChildren()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 100;
        root.Height = 200;

        var child0 = AsuraNode.Create(config);
        child0.FlexGrow = 1;
        root.Add(child0);

        var child1 = AsuraNode.Create(config);
        child1.FlexGrow = 1;
        root.Add(child1);

        root.CalculateLayout();

        Assert.Equal(100f, child0.Layout.Height);
        Assert.Equal(100f, child1.Layout.Height);
        Assert.Equal(100f, child1.Layout.Top);
        root.Dispose();
    }

    [Fact]
    public void LayoutValue_ImplicitFromFloat()
    {
        LayoutValue v = 42f;
        Assert.Equal(42f, v.Value);
    }

    [Fact]
    public void LayoutValue_Percent()
    {
        var v = LayoutValue.Percent(50);
        Assert.True(v.IsPercent);
    }

    [Fact]
    public void LayoutValue_Auto()
    {
        var v = LayoutValue.Auto;
        Assert.True(v.IsAuto);
    }

    [Fact]
    public void MeasureFunc_CalledDuringLayout()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.Width = 200;
        root.AlignItems = Align.FlexStart; // Prevent cross-axis stretch

        var leaf = AsuraNode.Create(config);
        bool called = false;
        leaf.SetMeasureFunc((node, w, wMode, h, hMode) =>
        {
            called = true;
            return new AsuraSize(50, 30);
        });
        root.Add(leaf);
        root.CalculateLayout();

        Assert.True(called);
        Assert.Equal(50f, leaf.Layout.Width);
        Assert.Equal(30f, leaf.Layout.Height);
        root.Dispose();
    }

    [Fact]
    public void Indexer_AccessesChildren()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        var child = AsuraNode.Create(config);
        root.Add(child);
        Assert.Same(child, root[0]);
        root.Dispose();
    }

    [Fact]
    public void Remove_RemovesChild()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        var child = AsuraNode.Create(config);
        root.Add(child);
        root.Remove(child);
        Assert.Equal(0, root.ChildCount);
        root.Dispose();
    }

    [Fact]
    public void Edges_All()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.Width = 200;
        root.Height = 200;
        root.Padding = Edges.All(10);

        var child = AsuraNode.Create(config);
        child.Width = 50;
        child.Height = 50;
        root.Add(child);

        root.CalculateLayout();
        Assert.Equal(10f, child.Layout.Left);
        Assert.Equal(10f, child.Layout.Top);
        root.Dispose();
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.Width = 100;
        root.Dispose();
        root.Dispose(); // Should not throw
    }
}
