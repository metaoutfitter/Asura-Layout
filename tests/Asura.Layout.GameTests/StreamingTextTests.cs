using Asura.Layout;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.GameTests;

public class StreamingTextTests
{
    [Fact]
    public void Relayout_AfterTextGrows()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 300;

        var textNode = AsuraNode.Create(config);
        float currentHeight = 20;
        textNode.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(w, currentHeight));
        root.Add(textNode);

        root.CalculateLayout();
        Assert.Equal(20f, textNode.Layout.Height);

        // Simulate streaming text growing
        currentHeight = 60;
        textNode.Internal.MarkDirtyAndPropagate();
        root.CalculateLayout();
        Assert.Equal(60f, textNode.Layout.Height);

        root.Dispose();
    }

    [Fact]
    public void MultipleMessages_RelayoutOnNewMessage()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 300;

        // Add first message
        var msg1 = AsuraNode.Create(config);
        msg1.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(w, 30));
        root.Add(msg1);

        root.CalculateLayout();
        Assert.Equal(30f, root.Layout.Height);

        // Add second message
        var msg2 = AsuraNode.Create(config);
        msg2.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(w, 40));
        root.Add(msg2);

        root.CalculateLayout();
        Assert.Equal(70f, root.Layout.Height); // 30 + 40
        Assert.Equal(30f, msg2.Layout.Top);

        root.Dispose();
    }
}
