using System;
using System.Runtime.CompilerServices;

namespace Asura.Layout.Core.Numeric;

internal readonly struct FloatOptional : IEquatable<FloatOptional>
{
    private readonly float _value;

    public FloatOptional() => _value = float.NaN;
    public FloatOptional(float value) => _value = value;

    public bool IsUndefined
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => float.IsNaN(_value);
    }

    public bool IsDefined
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => !float.IsNaN(_value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float Unwrap() => _value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float UnwrapOr(float defaultValue) => IsDefined ? _value : defaultValue;

    public bool Equals(FloatOptional other) =>
        (IsUndefined && other.IsUndefined) || _value == other._value;
    public override bool Equals(object? obj) => obj is FloatOptional other && Equals(other);
    public override int GetHashCode() => _value.GetHashCode();

    public static bool operator ==(FloatOptional left, FloatOptional right) => left.Equals(right);
    public static bool operator !=(FloatOptional left, FloatOptional right) => !left.Equals(right);
    public static bool operator >(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value > right._value;
    public static bool operator <(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value < right._value;
    public static bool operator >=(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value >= right._value;
    public static bool operator <=(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value <= right._value;

    public static FloatOptional operator +(FloatOptional lhs, FloatOptional rhs) =>
        new(lhs._value + rhs._value);

    public static implicit operator FloatOptional(float value) => new(value);
}
