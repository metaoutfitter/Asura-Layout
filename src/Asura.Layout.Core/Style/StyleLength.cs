using System;
using Asura.Layout.Core.Numeric;

namespace Asura.Layout.Core.Style;

/// <summary>
/// Represents a CSS length-percentage value (points, percent, auto, or undefined).
/// </summary>
internal readonly struct StyleLength : IEquatable<StyleLength>
{
    private enum StyleLengthUnit : byte
    {
        Undefined = 0,
        Point = 1,
        Percent = 2,
        Auto = 3,
    }

    private readonly FloatOptional _value;
    private readonly StyleLengthUnit _unit;

    private StyleLength(FloatOptional value, StyleLengthUnit unit)
    {
        _value = value;
        _unit = unit;
    }

    public static StyleLength Undefined() => new(new FloatOptional(), StyleLengthUnit.Undefined);
    public static StyleLength Auto() => new(new FloatOptional(), StyleLengthUnit.Auto);

    public static StyleLength Points(float value)
    {
        return float.IsNaN(value) || float.IsInfinity(value)
            ? Undefined()
            : new StyleLength(new FloatOptional(value), StyleLengthUnit.Point);
    }

    public static StyleLength Percent(float value)
    {
        return float.IsNaN(value) || float.IsInfinity(value)
            ? Undefined()
            : new StyleLength(new FloatOptional(value), StyleLengthUnit.Percent);
    }

    public bool IsAuto => _unit == StyleLengthUnit.Auto;
    public bool IsUndefined => _unit == StyleLengthUnit.Undefined;
    public bool IsDefined => !IsUndefined;
    public bool IsPoints => _unit == StyleLengthUnit.Point;
    public bool IsPercent => _unit == StyleLengthUnit.Percent;

    public FloatOptional Value => _value;

    public FloatOptional Resolve(float referenceLength)
    {
        return _unit switch
        {
            StyleLengthUnit.Point => _value,
            StyleLengthUnit.Percent => new FloatOptional(_value.Unwrap() * referenceLength * 0.01f),
            _ => new FloatOptional(),
        };
    }

    public bool Equals(StyleLength other) => _value == other._value && _unit == other._unit;
    public override bool Equals(object? obj) => obj is StyleLength other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(_value, _unit);

    public static bool operator ==(StyleLength left, StyleLength right) => left.Equals(right);
    public static bool operator !=(StyleLength left, StyleLength right) => !left.Equals(right);

    public bool InexactEquals(StyleLength other)
    {
        return _unit == other._unit && Comparison.InexactEquals(_value.Unwrap(), other._value.Unwrap());
    }
}
