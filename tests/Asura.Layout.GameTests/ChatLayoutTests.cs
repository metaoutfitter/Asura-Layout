using Asura.Layout;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.GameTests;

public class ChatLayoutTests
{
    [Fact]
    public void ChatBubbles_StackVertically()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 400;
        root.Height = 600;

        var container = AsuraNode.Create(config);
        container.FlexGrow = 1;
        container.FlexDirection = FlexDirection.Column;
        container.AlignItems = Align.FlexStart;
        root.Add(container);

        // Add 3 chat bubbles with measure funcs
        for (int i = 0; i < 3; i++)
        {
            var bubble = AsuraNode.Create(config);
            bubble.MaxWidth = LayoutValue.Percent(80);
            int height = 30 + i * 10;
            bubble.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(MathF.Min(w, 200), height));
            container.Add(bubble);
        }

        root.CalculateLayout();

        // Verify bubbles don't overlap
        for (int i = 1; i < container.ChildCount; i++)
        {
            var prev = container[i - 1];
            var curr = container[i];
            Assert.True(curr.Layout.Top >= prev.Layout.Top + prev.Layout.Height,
                $"Bubble {i} overlaps with bubble {i - 1}");
        }
        root.Dispose();
    }

    [Fact]
    public void UserBubble_AlignsRight()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 400;
        root.AlignItems = Align.FlexStart;

        var bubble = AsuraNode.Create(config);
        bubble.AlignSelf = Align.FlexEnd;
        bubble.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(150, 30));
        root.Add(bubble);

        root.CalculateLayout();

        Assert.Equal(250f, bubble.Layout.Left); // 400 - 150
        root.Dispose();
    }

    [Fact]
    public void ChatWithInputBar()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 400;
        root.Height = 600;

        // Message area - grows to fill
        var messages = AsuraNode.Create(config);
        messages.FlexGrow = 1;
        messages.FlexDirection = FlexDirection.Column;
        root.Add(messages);

        // Input bar - fixed height
        var inputBar = AsuraNode.Create(config);
        inputBar.Height = 50;
        root.Add(inputBar);

        root.CalculateLayout();

        Assert.Equal(550f, messages.Layout.Height); // 600 - 50
        Assert.Equal(50f, inputBar.Layout.Height);
        Assert.Equal(550f, inputBar.Layout.Top);
        root.Dispose();
    }
}
