using System;
using System.Runtime.InteropServices;

namespace Asura.Layout.Core.Style;

/// <summary>
/// 16-bit packed handle for compact style value storage.
/// Bit layout: [value: 12 bits][indexed: 1 bit][type: 3 bits]
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct StyleValueHandle : IEquatable<StyleValueHandle>
{
    private const ushort TypeMask    = 0b0000_0000_0000_0111;
    private const ushort IndexedMask = 0b0000_0000_0000_1000;
    private const ushort ValueMask   = 0b1111_1111_1111_0000;

    internal enum HandleType : byte
    {
        Undefined = 0,
        Point = 1,
        Percent = 2,
        Number = 3,
        Auto = 4,
        Keyword = 5,
    }

    internal enum KeywordType : byte
    {
        MaxContent = 0,
        FitContent = 1,
        Stretch = 2,
    }

    private ushort _repr;

    public static StyleValueHandle Undefined() => default;

    public static StyleValueHandle Auto()
    {
        var handle = new StyleValueHandle();
        handle.Type = HandleType.Auto;
        return handle;
    }

    public HandleType Type
    {
        readonly get => (HandleType)(_repr & TypeMask);
        internal set
        {
            _repr = (ushort)((_repr & ~TypeMask) | (byte)value);
        }
    }

    public readonly bool IsUndefined => Type == HandleType.Undefined;
    public readonly bool IsDefined => !IsUndefined;
    public readonly bool IsAuto => Type == HandleType.Auto;

    public readonly bool IsValueIndexed => (_repr & IndexedMask) != 0;

    internal void SetValueIsIndexed()
    {
        _repr |= IndexedMask;
    }

    public ushort Value
    {
        readonly get => (ushort)(_repr >> 4);
        internal set
        {
            _repr = (ushort)((_repr & ~ValueMask) | (value << 4));
        }
    }

    internal readonly bool IsKeyword(KeywordType keyword)
    {
        return Type == HandleType.Keyword && Value == (ushort)keyword;
    }

    public readonly bool Equals(StyleValueHandle other) => _repr == other._repr;
    public override readonly bool Equals(object? obj) => obj is StyleValueHandle other && Equals(other);
    public override readonly int GetHashCode() => _repr.GetHashCode();

    public static bool operator ==(StyleValueHandle left, StyleValueHandle right) => left.Equals(right);
    public static bool operator !=(StyleValueHandle left, StyleValueHandle right) => !left.Equals(right);
}
