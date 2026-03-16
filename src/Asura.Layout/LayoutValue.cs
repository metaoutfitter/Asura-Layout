using System;

namespace Asura.Layout;

public readonly struct LayoutValue : IEquatable<LayoutValue>
{
    public float Value { get; }
    public LayoutUnit Unit { get; }

    private LayoutValue(float value, LayoutUnit unit) { Value = value; Unit = unit; }

    public static LayoutValue Point(float value) => new(value, LayoutUnit.Point);
    public static LayoutValue Percent(float value) => new(value, LayoutUnit.Percent);
    public static LayoutValue Auto => new(float.NaN, LayoutUnit.Auto);
    public static LayoutValue Undefined => new(float.NaN, LayoutUnit.Undefined);
    public static LayoutValue MaxContent => new(float.NaN, LayoutUnit.MaxContent);
    public static LayoutValue FitContent => new(float.NaN, LayoutUnit.FitContent);
    public static LayoutValue Stretch => new(float.NaN, LayoutUnit.Stretch);

    public bool IsPercent => Unit == LayoutUnit.Percent;
    public bool IsAuto => Unit == LayoutUnit.Auto;
    public bool IsUndefined => Unit == LayoutUnit.Undefined;

    public static implicit operator LayoutValue(float value) => Point(value);

    public bool Equals(LayoutValue other) => Value.Equals(other.Value) && Unit == other.Unit;
    public override bool Equals(object? obj) => obj is LayoutValue other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Value, Unit);
    public static bool operator ==(LayoutValue left, LayoutValue right) => left.Equals(right);
    public static bool operator !=(LayoutValue left, LayoutValue right) => !left.Equals(right);
}

public enum LayoutUnit : byte { Undefined, Point, Percent, Auto, MaxContent, FitContent, Stretch }
