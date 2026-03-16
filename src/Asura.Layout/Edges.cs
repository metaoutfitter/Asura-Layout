namespace Asura.Layout;

using Asura.Layout.Core.Enums;

public readonly struct Edges
{
    // Store all 9 edge values
    internal readonly LayoutValue[] Values;

    private Edges(LayoutValue[] values) => Values = values;

    public static Edges All(float value) => All(LayoutValue.Point(value));
    public static Edges All(LayoutValue value)
    {
        var v = new LayoutValue[9];
        // Set all others to undefined
        for (int i = 0; i < 8; i++) v[i] = LayoutValue.Undefined;
        v[(int)Edge.All] = value;
        return new Edges(v);
    }

    public static Edges Symmetric(float horizontal, float vertical)
    {
        var v = new LayoutValue[9];
        for (int i = 0; i < 9; i++) v[i] = LayoutValue.Undefined;
        v[(int)Edge.Horizontal] = horizontal;
        v[(int)Edge.Vertical] = vertical;
        return new Edges(v);
    }

    // Allow setting individual edges
    public static Edges Create(
        LayoutValue left = default, LayoutValue top = default,
        LayoutValue right = default, LayoutValue bottom = default)
    {
        var v = new LayoutValue[9];
        for (int i = 0; i < 9; i++) v[i] = LayoutValue.Undefined;
        if (!left.IsUndefined) v[(int)Edge.Left] = left;
        if (!top.IsUndefined) v[(int)Edge.Top] = top;
        if (!right.IsUndefined) v[(int)Edge.Right] = right;
        if (!bottom.IsUndefined) v[(int)Edge.Bottom] = bottom;
        return new Edges(v);
    }
}
