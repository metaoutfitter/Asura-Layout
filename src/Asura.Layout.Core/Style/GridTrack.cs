using System;
using System.Collections.Generic;

namespace Asura.Layout.Core.Style;

/// <summary>
/// Represents a CSS grid track sizing function (minmax pair).
/// Maps to yoga::GridTrackSize.
/// </summary>
internal struct GridTrackSize : IEquatable<GridTrackSize>
{
    public StyleSizeLength MinSizingFunction;
    public StyleSizeLength MaxSizingFunction;

#pragma warning disable CS0649 // Fields assigned during grid track resolution
    public float BaseSize;
    public float GrowthLimit;
    public bool InfinitelyGrowable;
#pragma warning restore CS0649

    public static GridTrackSize AutoTrack() => new()
    {
        MinSizingFunction = StyleSizeLength.Auto(),
        MaxSizingFunction = StyleSizeLength.Auto(),
    };

    public static GridTrackSize Length(float points)
    {
        var len = StyleSizeLength.Points(points);
        return new GridTrackSize
        {
            MinSizingFunction = len,
            MaxSizingFunction = len,
        };
    }

    public static GridTrackSize Fr(float fraction) => new()
    {
        MinSizingFunction = StyleSizeLength.Auto(),
        MaxSizingFunction = StyleSizeLength.Stretch(),
    };

    public static GridTrackSize PercentTrack(float percentage)
    {
        var pct = StyleSizeLength.Percent(percentage);
        return new GridTrackSize
        {
            MinSizingFunction = pct,
            MaxSizingFunction = pct,
        };
    }

    public static GridTrackSize Minmax(StyleSizeLength min, StyleSizeLength max) => new()
    {
        MinSizingFunction = min,
        MaxSizingFunction = max,
    };

    public bool Equals(GridTrackSize other) =>
        MinSizingFunction == other.MinSizingFunction &&
        MaxSizingFunction == other.MaxSizingFunction;

    public override bool Equals(object? obj) => obj is GridTrackSize other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(MinSizingFunction, MaxSizingFunction);

    public static bool operator ==(GridTrackSize left, GridTrackSize right) => left.Equals(right);
    public static bool operator !=(GridTrackSize left, GridTrackSize right) => !left.Equals(right);
}
