using Asura.Layout;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.GameTests;

public class ScrollContainerTests
{
    [Fact]
    public void ChildrenExceedParent_OverflowScroll()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 300;
        root.Height = 200;
        root.Overflow = Overflow.Scroll;

        for (int i = 0; i < 10; i++)
        {
            var child = AsuraNode.Create(config);
            child.Height = 50;
            child.FlexShrink = 0; // Don't shrink
            root.Add(child);
        }

        root.CalculateLayout();

        // Children should be positioned sequentially even beyond parent bounds
        Assert.Equal(0f, root[0].Layout.Top);
        Assert.Equal(50f, root[1].Layout.Top);
        Assert.Equal(450f, root[9].Layout.Top);
        root.Dispose();
    }
}
