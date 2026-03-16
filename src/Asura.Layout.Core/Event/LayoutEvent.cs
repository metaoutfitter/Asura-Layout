#nullable enable
namespace Asura.Layout.Core.Event;

using System;
using Asura.Layout.Core.Enums;

internal static class LayoutEvent
{
    public static event Action<object, LayoutPassReason>? OnLayoutPassStart;
    public static event Action<object>? OnLayoutPassEnd;

    public static void RaiseLayoutPassStart(object node, LayoutPassReason reason)
        => OnLayoutPassStart?.Invoke(node, reason);

    public static void RaiseLayoutPassEnd(object node)
        => OnLayoutPassEnd?.Invoke(node);
}
