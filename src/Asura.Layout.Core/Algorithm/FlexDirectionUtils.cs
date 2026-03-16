namespace Asura.Layout.Core.Algorithm;

using System.Runtime.CompilerServices;
using Asura.Layout.Core.Enums;

internal static class FlexDirectionUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsRow(FlexDirection direction) =>
        direction == FlexDirection.Row || direction == FlexDirection.RowReverse;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Edge FlexStartEdge(FlexDirection direction) => direction switch
    {
        FlexDirection.Column => Edge.Top,
        FlexDirection.ColumnReverse => Edge.Bottom,
        FlexDirection.Row => Edge.Left,
        FlexDirection.RowReverse => Edge.Right,
        _ => Edge.Top,
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Dimension Dimension(FlexDirection direction) =>
        IsRow(direction) ? Enums.Dimension.Width : Enums.Dimension.Height;

    public static FlexDirection ResolveCrossDirection(FlexDirection mainAxis, Direction direction)
    {
        return IsColumn(mainAxis)
            ? ResolveDirection(FlexDirection.Row, direction)
            : FlexDirection.Column;
    }

    // PhysicalEdge versions of flex start/end edges (used by layout algorithm)
    public static PhysicalEdge FlexStartPhysicalEdge(FlexDirection direction) => direction switch
    {
        FlexDirection.Column => PhysicalEdge.Top,
        FlexDirection.ColumnReverse => PhysicalEdge.Bottom,
        FlexDirection.Row => PhysicalEdge.Left,
        FlexDirection.RowReverse => PhysicalEdge.Right,
        _ => PhysicalEdge.Top,
    };

    public static PhysicalEdge FlexEndPhysicalEdge(FlexDirection direction) => direction switch
    {
        FlexDirection.Column => PhysicalEdge.Bottom,
        FlexDirection.ColumnReverse => PhysicalEdge.Top,
        FlexDirection.Row => PhysicalEdge.Right,
        FlexDirection.RowReverse => PhysicalEdge.Left,
        _ => PhysicalEdge.Bottom,
    };

    public static bool NeedsTrailingPosition(FlexDirection axis) =>
        axis == FlexDirection.RowReverse || axis == FlexDirection.ColumnReverse;

    // PhysicalEdge versions of inline start/end edges (direction-aware physical edges)
    public static PhysicalEdge InlineStartPhysicalEdge(FlexDirection flexDirection, Direction direction)
    {
        if (IsRow(flexDirection))
            return direction == Direction.RTL ? PhysicalEdge.Right : PhysicalEdge.Left;
        return PhysicalEdge.Top;
    }

    public static PhysicalEdge InlineEndPhysicalEdge(FlexDirection flexDirection, Direction direction)
    {
        if (IsRow(flexDirection))
            return direction == Direction.RTL ? PhysicalEdge.Left : PhysicalEdge.Right;
        return PhysicalEdge.Bottom;
    }
}
