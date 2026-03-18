using System;
using Asura.Layout.Core.Numeric;

namespace Asura.Layout.Core.Style;

/// <summary>
/// Extends StyleLength with size keywords (MaxContent, FitContent, Stretch).
/// </summary>
internal readonly struct StyleSizeLength : IEquatable<StyleSizeLength>
{
    private enum StyleSizeLengthUnit : byte
    {
        Undefined = 0,
        Point = 1,
        Percent = 2,
        Auto = 3,
        MaxContent = 4,
        FitContent = 5,
        Stretch = 6,
    }

    private readonly FloatOptional _value;
    private readonly StyleSizeLengthUnit _unit;

    private StyleSizeLength(FloatOptional value, StyleSizeLengthUnit unit)
    {
        _value = value;
        _unit = unit;
    }

    public static StyleSizeLength Undefined() => new(new FloatOptional(), StyleSizeLengthUnit.Undefined);
    public static StyleSizeLength Auto() => new(new FloatOptional(), StyleSizeLengthUnit.Auto);
    public static StyleSizeLength MaxContent() => new(new FloatOptional(), StyleSizeLengthUnit.MaxContent);
    public static StyleSizeLength FitContent() => new(new FloatOptional(), StyleSizeLengthUnit.FitContent);
    public static StyleSizeLength Stretch() => new(new FloatOptional(), StyleSizeLengthUnit.Stretch);

    public static StyleSizeLength Points(float value)
    {
        return float.IsNaN(value) || float.IsInfinity(value)
            ? Undefined()
            : new StyleSizeLength(new FloatOptional(value), StyleSizeLengthUnit.Point);
    }

    public static StyleSizeLength Percent(float value)
    {
        return float.IsNaN(value) || float.IsInfinity(value)
            ? Undefined()
            : new StyleSizeLength(new FloatOptional(value), StyleSizeLengthUnit.Percent);
    }

    public bool IsAuto => _unit == StyleSizeLengthUnit.Auto;
    public bool IsUndefined => _unit == StyleSizeLengthUnit.Undefined;
    public bool IsDefined => !IsUndefined;
    public bool IsPoints => _unit == StyleSizeLengthUnit.Point;
    public bool IsPercent => _unit == StyleSizeLengthUnit.Percent;
    public bool IsMaxContent => _unit == StyleSizeLengthUnit.MaxContent;
    public bool IsFitContent => _unit == StyleSizeLengthUnit.FitContent;
    public bool IsStretch => _unit == StyleSizeLengthUnit.Stretch;

    public FloatOptional Value => _value;

    public FloatOptional Resolve(float referenceLength)
    {
        return _unit switch
        {
            StyleSizeLengthUnit.Point => _value,
            StyleSizeLengthUnit.Percent => new FloatOptional(_value.Unwrap() * referenceLength * 0.01f),
            _ => new FloatOptional(),
        };
    }

    public bool Equals(StyleSizeLength other) => _value == other._value && _unit == other._unit;
    public override bool Equals(object? obj) => obj is StyleSizeLength other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(_value, _unit);

    public static bool operator ==(StyleSizeLength left, StyleSizeLength right) => left.Equals(right);
    public static bool operator !=(StyleSizeLength left, StyleSizeLength right) => !left.Equals(right);

    public bool InexactEquals(StyleSizeLength other)
    {
        return _unit == other._unit && Comparison.InexactEquals(_value.Unwrap(), other._value.Unwrap());
    }
}
