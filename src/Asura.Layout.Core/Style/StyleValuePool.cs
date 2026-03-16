using System;
using System.Runtime.CompilerServices;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

namespace Asura.Layout.Core.Style;

/// <summary>
/// Stores and retrieves style values using compact bit-packing.
/// Small integer values (0-2047, plus sign) are packed inline in the 16-bit handle.
/// Larger floats are stored in the SmallValueBuffer.
/// </summary>
internal struct StyleValuePool
{
    private SmallValueBuffer _buffer;

    // --- Store methods that return new handles ---

    public StyleValueHandle Store(float value, Unit unit)
    {
        var handle = new StyleValueHandle();

        switch (unit)
        {
            case Unit.Undefined:
                handle.Type = StyleValueHandle.HandleType.Undefined;
                return handle;
            case Unit.Auto:
                handle.Type = StyleValueHandle.HandleType.Auto;
                return handle;
            case Unit.Point:
                StoreValue(ref handle, value, StyleValueHandle.HandleType.Point);
                return handle;
            case Unit.Percent:
                StoreValue(ref handle, value, StyleValueHandle.HandleType.Percent);
                return handle;
            default:
                handle.Type = StyleValueHandle.HandleType.Undefined;
                return handle;
        }
    }

    public StyleValueHandle StoreKeyword(ushort keyword)
    {
        var handle = new StyleValueHandle();
        handle.Type = StyleValueHandle.HandleType.Keyword;
        handle.Value = keyword;
        return handle;
    }

    // --- Store methods that modify existing handles (matching C++ API) ---

    public void Store(ref StyleValueHandle handle, StyleLength length)
    {
        if (length.IsUndefined)
        {
            handle.Type = StyleValueHandle.HandleType.Undefined;
        }
        else if (length.IsAuto)
        {
            handle.Type = StyleValueHandle.HandleType.Auto;
        }
        else
        {
            var type = length.IsPoints
                ? StyleValueHandle.HandleType.Point
                : StyleValueHandle.HandleType.Percent;
            StoreValue(ref handle, length.Value.Unwrap(), type);
        }
    }

    public void Store(ref StyleValueHandle handle, StyleSizeLength sizeValue)
    {
        if (sizeValue.IsUndefined)
        {
            handle.Type = StyleValueHandle.HandleType.Undefined;
        }
        else if (sizeValue.IsAuto)
        {
            handle.Type = StyleValueHandle.HandleType.Auto;
        }
        else if (sizeValue.IsMaxContent)
        {
            StoreKeyword(ref handle, StyleValueHandle.KeywordType.MaxContent);
        }
        else if (sizeValue.IsStretch)
        {
            StoreKeyword(ref handle, StyleValueHandle.KeywordType.Stretch);
        }
        else if (sizeValue.IsFitContent)
        {
            StoreKeyword(ref handle, StyleValueHandle.KeywordType.FitContent);
        }
        else
        {
            var type = sizeValue.IsPoints
                ? StyleValueHandle.HandleType.Point
                : StyleValueHandle.HandleType.Percent;
            StoreValue(ref handle, sizeValue.Value.Unwrap(), type);
        }
    }

    public void Store(ref StyleValueHandle handle, FloatOptional number)
    {
        if (number.IsUndefined)
        {
            handle.Type = StyleValueHandle.HandleType.Undefined;
        }
        else
        {
            StoreValue(ref handle, number.Unwrap(), StyleValueHandle.HandleType.Number);
        }
    }

    // --- Retrieval methods ---

    public readonly StyleLength GetLength(StyleValueHandle handle)
    {
        if (handle.IsUndefined)
            return StyleLength.Undefined();

        if (handle.IsAuto)
            return StyleLength.Auto();

        float value = handle.IsValueIndexed
            ? Unsafe.BitCast<uint, float>(_buffer.Get32(handle.Value))
            : UnpackInlineInteger(handle.Value);

        return handle.Type == StyleValueHandle.HandleType.Point
            ? StyleLength.Points(value)
            : StyleLength.Percent(value);
    }

    public readonly StyleSizeLength GetSize(StyleValueHandle handle)
    {
        if (handle.IsUndefined)
            return StyleSizeLength.Undefined();

        if (handle.IsAuto)
            return StyleSizeLength.Auto();

        if (handle.IsKeyword(StyleValueHandle.KeywordType.MaxContent))
            return StyleSizeLength.MaxContent();

        if (handle.IsKeyword(StyleValueHandle.KeywordType.FitContent))
            return StyleSizeLength.FitContent();

        if (handle.IsKeyword(StyleValueHandle.KeywordType.Stretch))
            return StyleSizeLength.Stretch();

        float value = handle.IsValueIndexed
            ? Unsafe.BitCast<uint, float>(_buffer.Get32(handle.Value))
            : UnpackInlineInteger(handle.Value);

        return handle.Type == StyleValueHandle.HandleType.Point
            ? StyleSizeLength.Points(value)
            : StyleSizeLength.Percent(value);
    }

    public readonly FloatOptional GetNumber(StyleValueHandle handle)
    {
        if (handle.IsUndefined)
            return new FloatOptional();

        float value = handle.IsValueIndexed
            ? Unsafe.BitCast<uint, float>(_buffer.Get32(handle.Value))
            : UnpackInlineInteger(handle.Value);

        return new FloatOptional(value);
    }

    // --- Private helpers ---

    private void StoreValue(ref StyleValueHandle handle, float value, StyleValueHandle.HandleType type)
    {
        handle.Type = type;

        if (handle.IsValueIndexed)
        {
            var newIndex = _buffer.Replace32(handle.Value, Unsafe.BitCast<float, uint>(value));
            handle.Value = newIndex;
        }
        else if (IsIntegerPackable(value))
        {
            handle.Value = PackInlineInteger(value);
        }
        else
        {
            var newIndex = _buffer.Push32(Unsafe.BitCast<float, uint>(value));
            handle.Value = newIndex;
            handle.SetValueIsIndexed();
        }
    }

    private void StoreKeyword(ref StyleValueHandle handle, StyleValueHandle.KeywordType keyword)
    {
        handle.Type = StyleValueHandle.HandleType.Keyword;

        if (handle.IsValueIndexed)
        {
            var newIndex = _buffer.Replace32(handle.Value, (uint)keyword);
            handle.Value = newIndex;
        }
        else
        {
            handle.Value = (ushort)keyword;
        }
    }

    private static bool IsIntegerPackable(float f)
    {
        const ushort maxInlineAbsValue = (1 << 11) - 1; // 2047
        var i = (int)f;
        return (float)i == f && i >= -maxInlineAbsValue && i <= maxInlineAbsValue;
    }

    private static ushort PackInlineInteger(float value)
    {
        ushort isNegative = (ushort)(value < 0 ? 1 : 0);
        return (ushort)((isNegative << 11) | ((int)value * (isNegative != 0 ? -1 : 1)));
    }

    private static float UnpackInlineInteger(ushort value)
    {
        const ushort signMask = 0b0000_1000_0000_0000;
        const ushort magnitudeMask = 0b0000_0111_1111_1111;
        bool isNegative = (value & signMask) != 0;
        return (float)((value & magnitudeMask) * (isNegative ? -1 : 1));
    }
}
