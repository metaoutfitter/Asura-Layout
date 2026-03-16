using Asura.Layout.Core.Algorithm;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class CacheTests
{
    [Fact]
    public void ExactMatch_CanUseCached()
    {
        Assert.True(LayoutCache.CanUseCachedMeasurement(
            SizingMode.StretchFit, 100f,
            SizingMode.StretchFit, 50f,
            SizingMode.StretchFit, 100f,
            SizingMode.StretchFit, 50f,
            100f, 50f));
    }

    [Fact]
    public void DifferentSize_CannotUseCached()
    {
        Assert.False(LayoutCache.CanUseCachedMeasurement(
            SizingMode.StretchFit, 200f,
            SizingMode.StretchFit, 50f,
            SizingMode.StretchFit, 100f,
            SizingMode.StretchFit, 50f,
            100f, 50f));
    }

    [Fact]
    public void MaxContent_StillFits()
    {
        // Old was MaxContent, new is smaller but still fits
        Assert.True(LayoutCache.CanUseCachedMeasurement(
            SizingMode.FitContent, 80f,
            SizingMode.StretchFit, 50f,
            SizingMode.MaxContent, float.NaN,
            SizingMode.StretchFit, 50f,
            60f, 50f));
    }

    [Fact]
    public void Undefined_BothUndefined_CanUseCached()
    {
        Assert.True(LayoutCache.CanUseCachedMeasurement(
            SizingMode.MaxContent, float.NaN,
            SizingMode.MaxContent, float.NaN,
            SizingMode.MaxContent, float.NaN,
            SizingMode.MaxContent, float.NaN,
            100f, 50f));
    }
}
