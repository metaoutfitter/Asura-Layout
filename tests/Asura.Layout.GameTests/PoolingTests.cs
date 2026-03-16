using Asura.Layout;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.GameTests;

public class PoolingTests
{
    [Fact]
    public void CreateDisposeLoop_NoErrors()
    {
        using var config = new AsuraConfig();
        for (int i = 0; i < 100; i++)
        {
            var root = AsuraNode.Create(config);
            root.Width = 200;
            root.Height = 200;

            var child = AsuraNode.Create(config);
            child.FlexGrow = 1;
            root.Add(child);

            root.CalculateLayout();
            Assert.Equal(200f, child.Layout.Height);
            root.Dispose();
        }
    }
}
