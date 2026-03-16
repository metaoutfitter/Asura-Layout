using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Asura.Layout.Core.Style;

/// <summary>
/// Fixed inline buffer with overflow to a list.
/// First 4 slots are stored inline to avoid heap allocation for common cases.
/// </summary>
internal struct SmallValueBuffer
{
    private const int InlineCapacity = 4;

    private uint _slot0;
    private uint _slot1;
    private uint _slot2;
    private uint _slot3;
    private int _inlineCount;
    private List<uint> _overflow;

    public SmallValueBuffer()
    {
        _slot0 = 0;
        _slot1 = 0;
        _slot2 = 0;
        _slot3 = 0;
        _inlineCount = 0;
        _overflow = null!;
    }

    public ushort Push32(uint value)
    {
        if (_inlineCount < InlineCapacity)
        {
            var index = (ushort)_inlineCount;
            SetInline(index, value);
            _inlineCount++;
            return index;
        }

        _overflow ??= new List<uint>();
        var overflowIndex = InlineCapacity + _overflow.Count;
        _overflow.Add(value);
        return (ushort)overflowIndex;
    }

    public readonly uint Get32(ushort index)
    {
        if (index < InlineCapacity)
            return GetInline(index);

        return _overflow![index - InlineCapacity];
    }

    public ushort Replace32(ushort index, uint value)
    {
        if (index < InlineCapacity)
        {
            SetInline(index, value);
            return index;
        }

        _overflow![index - InlineCapacity] = value;
        return index;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly uint GetInline(int index) => index switch
    {
        0 => _slot0,
        1 => _slot1,
        2 => _slot2,
        3 => _slot3,
        _ => throw new IndexOutOfRangeException()
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void SetInline(int index, uint value)
    {
        switch (index)
        {
            case 0: _slot0 = value; break;
            case 1: _slot1 = value; break;
            case 2: _slot2 = value; break;
            case 3: _slot3 = value; break;
            default: throw new IndexOutOfRangeException();
        }
    }
}
