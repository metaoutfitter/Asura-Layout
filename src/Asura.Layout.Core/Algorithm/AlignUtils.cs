namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;

internal static class AlignUtils
{
    public static Align ResolveChildAlignment(Node parent, Node child)
    {
        var align = child.Style.AlignSelf;
        if (align == Align.Auto)
            align = parent.Style.AlignItems;
        return align;
    }

    /// <summary>
    /// When remaining free space is negative, some justify/align values
    /// fall back to simpler behavior.
    /// </summary>
    public static Justify FallbackAlignment(Justify justify) => justify switch
    {
        Justify.SpaceBetween => Justify.FlexStart,
        Justify.SpaceAround => Justify.Center,
        Justify.SpaceEvenly => Justify.Center,
        Justify.Stretch => Justify.FlexStart,
        _ => justify,
    };

    public static Align FallbackAlignment(Align align) => align switch
    {
        Align.SpaceBetween => Align.FlexStart,
        Align.SpaceAround => Align.Center,
        Align.SpaceEvenly => Align.Center,
        Align.Stretch => Align.FlexStart,
        _ => align,
    };

    /// <summary>
    /// Converts SizingMode to MeasureMode for the measure callback.
    /// </summary>
    public static MeasureMode ToMeasureMode(SizingMode mode) => mode switch
    {
        SizingMode.StretchFit => MeasureMode.Exactly,
        SizingMode.FitContent => MeasureMode.AtMost,
        SizingMode.MaxContent => MeasureMode.Undefined,
        _ => MeasureMode.Undefined,
    };
}
