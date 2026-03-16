using Asura.Layout.Core.Algorithm;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class PixelGridTests
{
    [Theory]
    [InlineData(1.0, 1.0, false, false, 1.0)]
    [InlineData(1.5, 1.0, false, false, 2.0)]
    [InlineData(1.5, 1.0, true, false, 2.0)]
    [InlineData(1.5, 1.0, false, true, 1.0)]
    [InlineData(1.0, 2.0, false, false, 1.0)]
    [InlineData(1.25, 2.0, false, false, 1.5)]
    [InlineData(0.0, 1.0, false, false, 0.0)]
    [InlineData(-1.5, 1.0, false, false, -1.0)]
    public void RoundValueToPixelGrid(double value, double scale, bool ceil, bool floor, double expected)
    {
        Assert.Equal(expected, PixelGrid.RoundValueToPixelGrid(value, scale, ceil, floor), 5);
    }

    [Fact]
    public void ZeroScale_ReturnsValue()
    {
        Assert.Equal(1.5, PixelGrid.RoundValueToPixelGrid(1.5, 0.0, false, false));
    }
}
