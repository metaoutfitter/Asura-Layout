namespace Asura.Layout;

using Asura.Layout.Core.Enums;

public readonly struct AsuraSize(float width, float height)
{
    public float Width { get; } = width;
    public float Height { get; } = height;
}

public delegate AsuraSize MeasureFunction(
    AsuraNode node, float width, MeasureMode widthMode, float height, MeasureMode heightMode);

public delegate float BaselineFunction(AsuraNode node, float width, float height);

public delegate void DirtiedFunction(AsuraNode node);
