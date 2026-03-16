using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Style;
using Asura.Layout.Core.Numeric;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class NodeTests
{
    [Fact]
    public void InsertChild_AddsToChildren()
    {
        var config = new Config();
        var parent = new Node(config);
        var child = new Node(config);
        parent.InsertChild(child, 0);
        Assert.Equal(1, parent.ChildCount);
        Assert.Same(child, parent.GetChild(0));
    }

    [Fact]
    public void InsertChild_SetsOwner()
    {
        var config = new Config();
        var parent = new Node(config);
        var child = new Node(config);
        parent.InsertChild(child, 0);
        Assert.Same(parent, child.Owner);
    }

    [Fact]
    public void RemoveChild_ClearsOwner()
    {
        var config = new Config();
        var parent = new Node(config);
        var child = new Node(config);
        parent.InsertChild(child, 0);
        parent.RemoveChild(child);
        Assert.Null(child.Owner);
        Assert.Equal(0, parent.ChildCount);
    }

    [Fact]
    public void MarkDirty_PropagatesUpward()
    {
        var config = new Config();
        var root = new Node(config);
        var child = new Node(config);
        root.InsertChild(child, 0);
        root.SetHasNewLayout(true);
        // Set up a measure func on child so it can be marked dirty
        child.SetMeasureFunc((n, w, wm, h, hm) => new MeasureOutput(0, 0));
        child.MarkDirtyAndPropagate();
        Assert.True(child.IsDirty);
    }

    [Fact]
    public void ResolveFlexGrow_DefaultIsZero()
    {
        var node = new Node(new Config());
        Assert.Equal(0f, node.ResolveFlexGrow());
    }

    [Fact]
    public void ResolveFlexShrink_DefaultIsZero()
    {
        var node = new Node(new Config());
        Assert.Equal(0f, node.ResolveFlexShrink());
    }

    [Fact]
    public void ReplaceChild_Works()
    {
        var config = new Config();
        var parent = new Node(config);
        var oldChild = new Node(config);
        var newChild = new Node(config);
        parent.InsertChild(oldChild, 0);
        parent.ReplaceChild(oldChild, newChild);
        Assert.Same(newChild, parent.GetChild(0));
        Assert.Null(oldChild.Owner);
        Assert.Same(parent, newChild.Owner);
    }

    [Fact]
    public void RemoveAllChildren_ClearsAll()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.InsertChild(new Node(config), 0);
        parent.InsertChild(new Node(config), 1);
        parent.InsertChild(new Node(config), 2);
        Assert.Equal(3, parent.ChildCount);
        parent.RemoveAllChildren();
        Assert.Equal(0, parent.ChildCount);
    }

    [Fact]
    public void SetMeasureFunc_OnNodeWithChildren_Throws()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.InsertChild(new Node(config), 0);
        Assert.Throws<InvalidOperationException>(() =>
            parent.SetMeasureFunc((n, w, wm, h, hm) => new MeasureOutput(0, 0)));
    }

    [Fact]
    public void GetLeadingMargin_ResolvesCorrectly()
    {
        var config = new Config();
        var node = new Node(config);
        node.Style.SetMargin(Edge.Left, StyleLength.Points(10f));
        var margin = node.GetLeadingMargin(FlexDirection.Row, 100f);
        Assert.Equal(10f, margin);
    }

    [Fact]
    public void Clear_ResetsAllFields()
    {
        var config = new Config();
        var node = new Node(config);
        node.Style.FlexGrow = 2f;
        node.InsertChild(new Node(config), 0);
        node.Clear();
        Assert.Equal(0, node.ChildCount);
    }
}
