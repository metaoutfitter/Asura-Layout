namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Enums;

internal static class TrailingPosition
{
    // Maps a flex direction to its trailing physical edge for positioning
    public static PhysicalEdge TrailingEdge(FlexDirection direction) => direction switch
    {
        FlexDirection.Column => PhysicalEdge.Bottom,
        FlexDirection.ColumnReverse => PhysicalEdge.Top,
        FlexDirection.Row => PhysicalEdge.Right,
        FlexDirection.RowReverse => PhysicalEdge.Left,
        _ => PhysicalEdge.Bottom,
    };

    public static PhysicalEdge LeadingEdge(FlexDirection direction) => direction switch
    {
        FlexDirection.Column => PhysicalEdge.Top,
        FlexDirection.ColumnReverse => PhysicalEdge.Bottom,
        FlexDirection.Row => PhysicalEdge.Left,
        FlexDirection.RowReverse => PhysicalEdge.Right,
        _ => PhysicalEdge.Top,
    };
}
