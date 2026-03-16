using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class FlexDirectionUtilsTests
{
    [Theory]
    [InlineData(FlexDirection.Row, true)]
    [InlineData(FlexDirection.RowReverse, true)]
    [InlineData(FlexDirection.Column, false)]
    [InlineData(FlexDirection.ColumnReverse, false)]
    public void IsRow(FlexDirection dir, bool expected) =>
        Assert.Equal(expected, FlexDirectionUtils.IsRow(dir));

    [Theory]
    [InlineData(FlexDirection.Column, true)]
    [InlineData(FlexDirection.ColumnReverse, true)]
    [InlineData(FlexDirection.Row, false)]
    [InlineData(FlexDirection.RowReverse, false)]
    public void IsColumn(FlexDirection dir, bool expected) =>
        Assert.Equal(expected, FlexDirectionUtils.IsColumn(dir));

    [Theory]
    [InlineData(FlexDirection.Row, FlexDirection.Column)]
    [InlineData(FlexDirection.Column, FlexDirection.Row)]
    [InlineData(FlexDirection.RowReverse, FlexDirection.Column)]
    [InlineData(FlexDirection.ColumnReverse, FlexDirection.Row)]
    public void CrossDirection(FlexDirection main, FlexDirection expectedCross) =>
        Assert.Equal(expectedCross, FlexDirectionUtils.CrossDirection(main));

    [Fact]
    public void FlexStartEdge_Row() =>
        Assert.Equal(Edge.Left, FlexDirectionUtils.FlexStartEdge(FlexDirection.Row));

    [Fact]
    public void FlexStartEdge_Column() =>
        Assert.Equal(Edge.Top, FlexDirectionUtils.FlexStartEdge(FlexDirection.Column));

    [Fact]
    public void FlexEndEdge_Row() =>
        Assert.Equal(Edge.Right, FlexDirectionUtils.FlexEndEdge(FlexDirection.Row));

    [Fact]
    public void FlexEndEdge_RowReverse() =>
        Assert.Equal(Edge.Left, FlexDirectionUtils.FlexEndEdge(FlexDirection.RowReverse));

    [Fact]
    public void InlineStartEdge_Row_LTR() =>
        Assert.Equal(Edge.Left, FlexDirectionUtils.InlineStartEdge(FlexDirection.Row, Direction.LTR));

    [Fact]
    public void InlineStartEdge_Row_RTL() =>
        Assert.Equal(Edge.Right, FlexDirectionUtils.InlineStartEdge(FlexDirection.Row, Direction.RTL));

    [Fact]
    public void ResolveDirection_Row_RTL() =>
        Assert.Equal(FlexDirection.RowReverse, FlexDirectionUtils.ResolveDirection(FlexDirection.Row, Direction.RTL));

    [Fact]
    public void ResolveDirection_Row_LTR() =>
        Assert.Equal(FlexDirection.Row, FlexDirectionUtils.ResolveDirection(FlexDirection.Row, Direction.LTR));

    [Theory]
    [InlineData(FlexDirection.Row, (int)Dimension.Width)]
    [InlineData(FlexDirection.RowReverse, (int)Dimension.Width)]
    [InlineData(FlexDirection.Column, (int)Dimension.Height)]
    [InlineData(FlexDirection.ColumnReverse, (int)Dimension.Height)]
    internal void GetDimension(FlexDirection dir, int expected) =>
        Assert.Equal((Dimension)expected, FlexDirectionUtils.Dimension(dir));
}
