using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Style;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class AbsoluteLayoutTests
{
    // Note: Full absolute layout testing requires CalculateLayout to be working.
    // These are unit tests for the helper functions.

    [Fact]
    public void AbsoluteLayout_ClassExists()
    {
        // Verify the static class exists and compiles
        Assert.NotNull(typeof(AbsoluteLayoutAlgorithm));
    }

    [Fact]
    public void LayoutAbsoluteChild_SetsPositionForAbsoluteChild()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        var child = new Node(config);
        child.Style.PositionType = PositionType.Absolute;
        child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        parent.InsertChild(child, 0);

        AbsoluteLayoutAlgorithm.LayoutAbsoluteChild(
            parent, parent, child,
            containingBlockWidth: 200f,
            containingBlockHeight: 200f,
            widthSizingMode: SizingMode.StretchFit,
            direction: Direction.LTR,
            generationCount: 0,
            depth: 0,
            totalNodeCount: 0);

        // Child should have its dimensions set
        Assert.Equal(50f, child.Layout.GetDimension(Dimension.Width));
        Assert.Equal(50f, child.Layout.GetDimension(Dimension.Height));
    }

    [Fact]
    public void LayoutAbsoluteChild_WithInsets_PositionsFromLeadingEdge()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        var child = new Node(config);
        child.Style.PositionType = PositionType.Absolute;
        child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        child.Style.SetPosition(Edge.Left, StyleLength.Points(10));
        child.Style.SetPosition(Edge.Top, StyleLength.Points(20));
        parent.InsertChild(child, 0);

        AbsoluteLayoutAlgorithm.LayoutAbsoluteChild(
            parent, parent, child,
            containingBlockWidth: 200f,
            containingBlockHeight: 200f,
            widthSizingMode: SizingMode.StretchFit,
            direction: Direction.LTR,
            generationCount: 0,
            depth: 0,
            totalNodeCount: 0);

        Assert.Equal(10f, child.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(20f, child.Layout.GetPosition(PhysicalEdge.Top));
    }

    [Fact]
    public void LayoutAbsoluteChild_WithBothInsets_ComputesDimensionFromInsets()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        var child = new Node(config);
        child.Style.PositionType = PositionType.Absolute;
        // No explicit width — should be computed from left + right insets
        child.Style.SetPosition(Edge.Left, StyleLength.Points(10));
        child.Style.SetPosition(Edge.Right, StyleLength.Points(20));
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        parent.InsertChild(child, 0);

        AbsoluteLayoutAlgorithm.LayoutAbsoluteChild(
            parent, parent, child,
            containingBlockWidth: 200f,
            containingBlockHeight: 200f,
            widthSizingMode: SizingMode.StretchFit,
            direction: Direction.LTR,
            generationCount: 0,
            depth: 0,
            totalNodeCount: 0);

        // Width should be 200 - 10 - 20 = 170
        Assert.Equal(170f, child.Layout.GetDimension(Dimension.Width));
        Assert.Equal(10f, child.Layout.GetPosition(PhysicalEdge.Left));
    }

    [Fact]
    public void LayoutAbsoluteDescendants_SkipsNonAbsoluteChildren()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        var relativeChild = new Node(config);
        relativeChild.Style.PositionType = PositionType.Relative;
        parent.InsertChild(relativeChild, 0);

        // Should not throw
        AbsoluteLayoutAlgorithm.LayoutAbsoluteDescendants(
            parent, parent,
            SizingMode.StretchFit, Direction.LTR,
            200f, 200f,
            0, 0, 0);
    }
}
