namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

internal static class LayoutCache
{
    public static bool CanUseCachedMeasurement(
        SizingMode widthMode, float availableWidth,
        SizingMode heightMode, float availableHeight,
        SizingMode lastWidthMode, float lastAvailableWidth,
        SizingMode lastHeightMode, float lastAvailableHeight,
        float lastComputedWidth, float lastComputedHeight)
    {
        if (Comparison.IsDefined(lastComputedHeight) && lastComputedHeight < 0 ||
            Comparison.IsDefined(lastComputedWidth) && lastComputedWidth < 0)
            return false;

        bool hasSameWidthSpec = lastWidthMode == widthMode && Comparison.InexactEquals(lastAvailableWidth, availableWidth);
        bool hasSameHeightSpec = lastHeightMode == heightMode && Comparison.InexactEquals(lastAvailableHeight, availableHeight);

        if (hasSameWidthSpec && hasSameHeightSpec)
            return true;

        bool widthMatch = SizeIsExactAndMatchesOldMeasuredSize(widthMode, availableWidth, lastComputedWidth) ||
                         OldSizeIsMaxContentAndStillFits(widthMode, availableWidth, lastWidthMode, lastComputedWidth) ||
                         NewSizeIsStricterAndStillValid(widthMode, availableWidth, lastWidthMode, lastAvailableWidth, lastComputedWidth);

        bool heightMatch = SizeIsExactAndMatchesOldMeasuredSize(heightMode, availableHeight, lastComputedHeight) ||
                          OldSizeIsMaxContentAndStillFits(heightMode, availableHeight, lastHeightMode, lastComputedHeight) ||
                          NewSizeIsStricterAndStillValid(heightMode, availableHeight, lastHeightMode, lastAvailableHeight, lastComputedHeight);

        return widthMatch && heightMatch;
    }

    // Helper: exact mode and size matches old computed
    private static bool SizeIsExactAndMatchesOldMeasuredSize(
        SizingMode sizeMode, float size, float lastComputedSize) =>
        sizeMode == SizingMode.StretchFit && Comparison.InexactEquals(size, lastComputedSize);

    // Helper: old was unconstrained and result still fits in new constraint
    private static bool OldSizeIsMaxContentAndStillFits(
        SizingMode sizeMode, float size, SizingMode lastSizeMode, float lastComputedSize) =>
        sizeMode == SizingMode.FitContent &&
        lastSizeMode == SizingMode.MaxContent &&
        Comparison.IsDefined(size) &&
        Comparison.IsDefined(lastComputedSize) &&
        size >= lastComputedSize;

    // Helper: new constraint is stricter but computed size still valid
    private static bool NewSizeIsStricterAndStillValid(
        SizingMode sizeMode, float size,
        SizingMode lastSizeMode, float lastSize,
        float lastComputedSize) =>
        lastSizeMode == sizeMode &&
        Comparison.IsDefined(lastSize) &&
        Comparison.IsDefined(size) &&
        Comparison.IsDefined(lastComputedSize) &&
        lastSize > size &&
        (lastComputedSize <= size || Comparison.InexactEquals(size, lastComputedSize));
}
