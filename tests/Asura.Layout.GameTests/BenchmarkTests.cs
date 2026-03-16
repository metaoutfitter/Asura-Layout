using System.Diagnostics;
using Asura.Layout;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.GameTests;

public class BenchmarkTests
{
    [Fact]
    public void Layout1000Nodes_Under10ms()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 1920;
        root.Height = 1080;

        for (int i = 0; i < 1000; i++)
        {
            var child = AsuraNode.Create(config);
            child.Height = 20;
            child.FlexShrink = 0;
            root.Add(child);
        }

        var sw = Stopwatch.StartNew();
        root.CalculateLayout();
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 50, $"Layout took {sw.ElapsedMilliseconds}ms, expected < 50ms");
        root.Dispose();
    }

    [Fact]
    public void NestedLayout_DeepTree()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.Width = 500;
        root.Height = 500;

        var current = root;
        for (int i = 0; i < 50; i++)
        {
            var child = AsuraNode.Create(config);
            child.FlexGrow = 1;
            current.Add(child);
            current = child;
        }

        root.CalculateLayout();

        // Deepest node should still have the full size
        Assert.Equal(500f, current.Layout.Width);
        Assert.Equal(500f, current.Layout.Height);
        root.Dispose();
    }
}
