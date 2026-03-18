using System;

namespace Asura.Layout.Core.Style;

/// <summary>
/// Represents a CSS grid line placement (auto, integer, or span).
/// Maps to yoga::GridLine.
/// </summary>
internal struct GridLine : IEquatable<GridLine>
{
    public GridLineType Type;
    public int Integer;

    public GridLine()
    {
        Type = GridLineType.Auto;
        Integer = 0;
    }

    public static GridLine Auto() => new() { Type = GridLineType.Auto, Integer = 0 };

    public static GridLine FromInteger(int value) => new() { Type = GridLineType.Integer, Integer = value };

    public static GridLine Span(int value) => new() { Type = GridLineType.Span, Integer = value };

    public bool IsAuto => Type == GridLineType.Auto;
    public bool IsInteger => Type == GridLineType.Integer;
    public bool IsSpan => Type == GridLineType.Span;

    public bool Equals(GridLine other) => Type == other.Type && Integer == other.Integer;
    public override bool Equals(object? obj) => obj is GridLine other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Type, Integer);

    public static bool operator ==(GridLine left, GridLine right) => left.Equals(right);
    public static bool operator !=(GridLine left, GridLine right) => !left.Equals(right);
}

internal enum GridLineType : byte
{
    Auto,
    Integer,
    Span,
}
