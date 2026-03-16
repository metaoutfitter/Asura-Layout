using Asura.Layout.Core.Style;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class StyleTests
{
    [Fact]
    public void Default_FlexDirection_IsColumn()
    {
        var style = new Style();
        Assert.Equal(FlexDirection.Column, style.FlexDirection);
    }

    [Fact]
    public void Default_Display_IsFlex()
    {
        var style = new Style();
        Assert.Equal(Display.Flex, style.Display);
    }

    [Fact]
    public void SetAndGet_FlexGrow()
    {
        var style = new Style();
        style.FlexGrow = 2f;
        Assert.Equal(2f, style.FlexGrow);
    }

    [Fact]
    public void SetMargin_ByEdge()
    {
        var style = new Style();
        style.SetMargin(Edge.Left, StyleLength.Points(10f));
        var resolved = style.GetResolvedMargin(Edge.Left);
        Assert.Equal(10f, resolved.Resolve(0).Unwrap());
    }

    [Fact]
    public void SetPadding_AllEdge_FallsBackCorrectly()
    {
        var style = new Style();
        style.SetPadding(Edge.All, StyleLength.Points(8f));
        // Querying specific edge with no specific value should fall back to All
        var left = style.GetResolvedPadding(Edge.Left);
        Assert.Equal(8f, left.Resolve(0).Unwrap());
    }

    [Fact]
    public void SetDimension_Width()
    {
        var style = new Style();
        style.SetDimension(Dimension.Width, StyleSizeLength.Points(100f));
        var resolved = style.GetDimension(Dimension.Width);
        Assert.Equal(100f, resolved.Resolve(0).Unwrap());
    }

    [Fact]
    public void SetMinDimension()
    {
        var style = new Style();
        style.SetMinDimension(Dimension.Height, StyleSizeLength.Points(50f));
        Assert.Equal(50f, style.GetMinDimension(Dimension.Height).Resolve(0).Unwrap());
    }

    [Fact]
    public void SetMaxDimension()
    {
        var style = new Style();
        style.SetMaxDimension(Dimension.Width, StyleSizeLength.Points(300f));
        Assert.Equal(300f, style.GetMaxDimension(Dimension.Width).Resolve(0).Unwrap());
    }

    [Fact]
    public void SetBorder_ByEdge()
    {
        var style = new Style();
        style.SetBorder(Edge.Top, StyleLength.Points(2f));
        Assert.Equal(2f, style.GetResolvedBorder(Edge.Top).Resolve(0).Unwrap());
    }

    [Fact]
    public void SetPosition_ByEdge()
    {
        var style = new Style();
        style.SetPosition(Edge.Left, StyleLength.Points(20f));
        Assert.Equal(20f, style.GetResolvedPosition(Edge.Left).Resolve(0).Unwrap());
    }

    [Fact]
    public void SetGap_Column()
    {
        var style = new Style();
        style.SetGap(Gutter.Column, StyleLength.Points(16f));
        Assert.Equal(16f, style.GetResolvedGap(Gutter.Column).Resolve(0).Unwrap());
    }

    [Fact]
    public void Default_AspectRatio_IsUndefined()
    {
        var style = new Style();
        Assert.True(style.AspectRatio.IsUndefined);
    }

    [Fact]
    public void ComputeInlineStartMargin_Row_LTR()
    {
        var style = new Style();
        style.SetMargin(Edge.Start, StyleLength.Points(10f));
        var resolved = style.ComputeInlineStartMargin(FlexDirection.Row, Direction.LTR);
        Assert.Equal(10f, resolved.Resolve(0).Unwrap());
    }
}
