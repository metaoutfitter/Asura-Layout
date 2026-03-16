using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class EnumTests
{
    [Fact]
    public void Align_HasCorrectValueCount() =>
        Assert.Equal(11, Enum.GetValues<Align>().Length);

    [Fact]
    public void Edge_HasCorrectValues()
    {
        Assert.Equal(0, (int)Edge.Left);
        Assert.Equal(8, (int)Edge.All);
    }

    [Fact]
    public void Errata_SupportsFlags() =>
        Assert.Equal(
            Errata.StretchFlexBasis | Errata.AbsolutePositionWithoutInsetsExcludesPadding | Errata.AbsolutePercentAgainstInnerSize,
            Errata.Classic);

    [Fact]
    public void Display_HasGridValue() =>
        Assert.Equal(3, (int)Display.Grid);

    [Fact]
    public void Unit_Has7Values() =>
        Assert.Equal(7, Enum.GetValues<Unit>().Length);

    [Fact]
    public void SizingMode_Has3Values() =>
        Assert.Equal(3, Enum.GetValues<SizingMode>().Length);
}
