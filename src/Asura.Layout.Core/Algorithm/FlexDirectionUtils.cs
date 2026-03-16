namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Enums;

internal static class FlexDirectionUtils
{
    public static bool IsRow(FlexDirection direction) =>
        direction == FlexDirection.Row || direction == FlexDirection.RowReverse;

    public static bool IsColumn(FlexDirection direction) =>
        direction == FlexDirection.Column || direction == FlexDirection.ColumnReverse;

    public static FlexDirection ResolveDirection(FlexDirection flexDirection, Direction direction)
    {
        if (direction == Direction.RTL)
        {
            if (flexDirection == FlexDirection.Row) return FlexDirection.RowReverse;
            if (flexDirection == FlexDirection.RowReverse) return FlexDirection.Row;
        }
        return flexDirection;
    }

    public static FlexDirection CrossDirection(FlexDirection direction) =>
        IsColumn(direction) ? FlexDirection.Row : FlexDirection.Column;

    public static Edge FlexStartEdge(FlexDirection direction) => direction switch
    {
        FlexDirection.Column => Edge.Top,
        FlexDirection.ColumnReverse => Edge.Bottom,
        FlexDirection.Row => Edge.Left,
        FlexDirection.RowReverse => Edge.Right,
        _ => Edge.Top,
    };

    public static Edge FlexEndEdge(FlexDirection direction) => direction switch
    {
        FlexDirection.Column => Edge.Bottom,
        FlexDirection.ColumnReverse => Edge.Top,
        FlexDirection.Row => Edge.Right,
        FlexDirection.RowReverse => Edge.Left,
        _ => Edge.Bottom,
    };

    public static Edge InlineStartEdge(FlexDirection flexDirection, Direction direction)
    {
        if (IsRow(flexDirection))
            return direction == Direction.RTL ? Edge.Right : Edge.Left;
        return Edge.Top;
    }

    public static Edge InlineEndEdge(FlexDirection flexDirection, Direction direction)
    {
        if (IsRow(flexDirection))
            return direction == Direction.RTL ? Edge.Left : Edge.Right;
        return Edge.Bottom;
    }

    public static Dimension Dimension(FlexDirection direction) =>
        IsRow(direction) ? Enums.Dimension.Width : Enums.Dimension.Height;
}
