using Asura.Layout.Core.Style;
using Asura.Layout.Core.Numeric;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class StyleLengthTests
{
    [Fact]
    public void Points_ResolvesToValue()
    {
        var length = StyleLength.Points(100f);
        var resolved = length.Resolve(200f);
        Assert.Equal(100f, resolved.Unwrap());
    }

    [Fact]
    public void Percent_ResolvesAgainstReference()
    {
        var length = StyleLength.Percent(50f);
        var resolved = length.Resolve(200f);
        Assert.Equal(100f, resolved.Unwrap());
    }

    [Fact]
    public void Auto_IsUndefinedOnResolve()
    {
        var length = StyleLength.Auto();
        Assert.True(length.Resolve(200f).IsUndefined);
    }

    [Fact]
    public void Undefined_IsUndefinedOnResolve()
    {
        var length = StyleLength.Undefined();
        Assert.True(length.Resolve(200f).IsUndefined);
    }
}

public class StyleSizeLengthTests
{
    [Fact]
    public void Points_ResolvesToValue()
    {
        var sz = StyleSizeLength.Points(100f);
        var resolved = sz.Resolve(200f);
        Assert.Equal(100f, resolved.Unwrap());
    }

    [Fact]
    public void MaxContent_IsMaxContent()
    {
        var sz = StyleSizeLength.MaxContent();
        Assert.True(sz.IsMaxContent);
    }

    [Fact]
    public void FitContent_IsFitContent()
    {
        var sz = StyleSizeLength.FitContent();
        Assert.True(sz.IsFitContent);
    }

    [Fact]
    public void Stretch_IsStretch()
    {
        var sz = StyleSizeLength.Stretch();
        Assert.True(sz.IsStretch);
    }
}

public class StyleValuePoolTests
{
    [Fact]
    public void StoreAndRetrieve_SmallInt()
    {
        var pool = new StyleValuePool();
        var handle = pool.Store(42f, Unit.Point);
        var length = pool.GetLength(handle);
        Assert.Equal(42f, length.Resolve(0).Unwrap());
    }

    [Fact]
    public void StoreAndRetrieve_LargeFloat()
    {
        var pool = new StyleValuePool();
        var handle = pool.Store(123.456f, Unit.Point);
        var length = pool.GetLength(handle);
        Assert.True(Comparison.InexactEquals(123.456f, length.Resolve(0).Unwrap()));
    }

    [Fact]
    public void StorePercent_ResolvesCorrectly()
    {
        var pool = new StyleValuePool();
        var handle = pool.Store(50f, Unit.Percent);
        var length = pool.GetLength(handle);
        Assert.Equal(100f, length.Resolve(200f).Unwrap());
    }

    [Fact]
    public void StoreAuto_ReturnsAutoLength()
    {
        var pool = new StyleValuePool();
        var handle = pool.Store(0f, Unit.Auto);
        var length = pool.GetLength(handle);
        Assert.True(length.IsAuto);
    }

    [Fact]
    public void StoreUndefined_ReturnsUndefinedLength()
    {
        var pool = new StyleValuePool();
        var handle = pool.Store(0f, Unit.Undefined);
        var length = pool.GetLength(handle);
        Assert.True(length.IsUndefined);
    }

    [Fact]
    public void GetSize_WithKeywords()
    {
        var pool = new StyleValuePool();
        var handleMax = pool.StoreKeyword(0); // MaxContent
        var handleFit = pool.StoreKeyword(1); // FitContent
        var handleStr = pool.StoreKeyword(2); // Stretch
        Assert.True(pool.GetSize(handleMax).IsMaxContent);
        Assert.True(pool.GetSize(handleFit).IsFitContent);
        Assert.True(pool.GetSize(handleStr).IsStretch);
    }
}
