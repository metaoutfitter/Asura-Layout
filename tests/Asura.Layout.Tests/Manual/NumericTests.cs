using Asura.Layout.Core.Numeric;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class FloatOptionalTests
{
    [Fact]
    public void Default_IsUndefined()
    {
        var opt = new FloatOptional();
        Assert.True(opt.IsUndefined);
        Assert.False(opt.IsDefined);
    }

    [Fact]
    public void WithValue_IsDefined()
    {
        var opt = new FloatOptional(42f);
        Assert.True(opt.IsDefined);
        Assert.Equal(42f, opt.Unwrap());
    }

    [Fact]
    public void UnwrapOr_ReturnsDefaultWhenUndefined()
    {
        Assert.Equal(42f, new FloatOptional(42f).UnwrapOr(0f));
        Assert.Equal(99f, new FloatOptional().UnwrapOr(99f));
    }

    [Fact]
    public void Equality_BothUndefined_AreEqual()
    {
        Assert.Equal(new FloatOptional(), new FloatOptional());
    }

    [Fact]
    public void Comparison_DefinedValues()
    {
        Assert.True(new FloatOptional(5f) > new FloatOptional(3f));
        Assert.True(new FloatOptional(3f) < new FloatOptional(5f));
        Assert.False(new FloatOptional() > new FloatOptional(3f)); // undefined comparisons are false
    }

    [Fact]
    public void ImplicitConversion_FromFloat()
    {
        FloatOptional opt = 42f;
        Assert.Equal(42f, opt.Unwrap());
    }
}

public class ComparisonTests
{
    [Fact]
    public void InexactEquals_WithinEpsilon()
    {
        Assert.True(Comparison.InexactEquals(1.0f, 1.00001f));
        Assert.False(Comparison.InexactEquals(1.0f, 2.0f));
    }

    [Fact]
    public void InexactEquals_BothNaN()
    {
        Assert.True(Comparison.InexactEquals(float.NaN, float.NaN));
    }

    [Fact]
    public void IsUndefined_ForNaN() =>
        Assert.True(Comparison.IsUndefined(float.NaN));

    [Fact]
    public void IsDefined_ForRegularValue() =>
        Assert.True(Comparison.IsDefined(42f));

    [Fact]
    public void MaxOrDefined_PicksDefined()
    {
        Assert.Equal(5f, Comparison.MaxOrDefined(float.NaN, 5f));
        Assert.Equal(10f, Comparison.MaxOrDefined(10f, 5f));
    }

    [Fact]
    public void MinOrDefined_PicksDefined()
    {
        Assert.Equal(5f, Comparison.MinOrDefined(float.NaN, 5f));
        Assert.Equal(5f, Comparison.MinOrDefined(10f, 5f));
    }
}
