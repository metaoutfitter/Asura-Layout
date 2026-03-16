namespace Asura.Layout;

public readonly struct LayoutResult
{
    public float Left { get; init; }
    public float Top { get; init; }
    public float Width { get; init; }
    public float Height { get; init; }
    public float Right => Left + Width;
    public float Bottom => Top + Height;
}
