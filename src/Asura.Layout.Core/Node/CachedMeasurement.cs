namespace Asura.Layout.Core.Node;

using Asura.Layout.Core.Enums;

internal struct CachedMeasurement
{
    public float AvailableWidth;
    public float AvailableHeight;
    public SizingMode WidthSizingMode;
    public SizingMode HeightSizingMode;
    public float ComputedWidth;
    public float ComputedHeight;

    public CachedMeasurement()
    {
        AvailableWidth = float.NaN;
        AvailableHeight = float.NaN;
        WidthSizingMode = SizingMode.MaxContent;
        HeightSizingMode = SizingMode.MaxContent;
        ComputedWidth = float.NaN;
        ComputedHeight = float.NaN;
    }
}
