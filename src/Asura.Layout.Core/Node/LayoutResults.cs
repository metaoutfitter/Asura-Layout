namespace Asura.Layout.Core.Node;

using System;
using System.Runtime.CompilerServices;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

internal class LayoutResults
{
    // This value was chosen based on empirical data:
    // 98% of analyzed layouts require less than 8 entries.
    public const int MaxCachedMeasurements = 8;

    public uint ComputedFlexBasisGeneration;
    public FloatOptional ComputedFlexBasis = new();

    // Instead of recomputing the entire layout every single time, we cache some
    // information to break early when nothing changed
    public uint GenerationCount;
    public uint ConfigVersion;
    public Direction LastOwnerDirection = Direction.Inherit;

    public uint NextCachedMeasurementsIndex;
    public CachedMeasurementCache CachedMeasurements = CachedMeasurementCache.Create();
    public CachedMeasurement CachedLayout = new();

    public Direction Direction { get; set; } = Direction.Inherit;
    public bool HadOverflow { get; set; }

    private readonly float[] _dimensions = { float.NaN, float.NaN };
    private readonly float[] _measuredDimensions = { float.NaN, float.NaN };
    private readonly float[] _rawDimensions = { float.NaN, float.NaN };
    private readonly float[] _position = new float[4];
    private readonly float[] _margin = new float[4];
    private readonly float[] _border = new float[4];
    private readonly float[] _padding = new float[4];

    public float GetPosition(PhysicalEdge edge) => _position[(int)edge];
    public void SetPosition(PhysicalEdge edge, float value) => _position[(int)edge] = value;

    public float GetDimension(Dimension axis) => _dimensions[(int)axis];
    public void SetDimension(Dimension axis, float value) => _dimensions[(int)axis] = value;

    public float GetMeasuredDimension(Dimension axis) => _measuredDimensions[(int)axis];
    public void SetMeasuredDimension(Dimension axis, float value) => _measuredDimensions[(int)axis] = value;

    public float GetRawDimension(Dimension axis) => _rawDimensions[(int)axis];
    public void SetRawDimension(Dimension axis, float value) => _rawDimensions[(int)axis] = value;

    public float GetMargin(PhysicalEdge edge) => _margin[(int)edge];
    public void SetMargin(PhysicalEdge edge, float value) => _margin[(int)edge] = value;

    public float GetBorder(PhysicalEdge edge) => _border[(int)edge];
    public void SetBorder(PhysicalEdge edge, float value) => _border[(int)edge] = value;

    public float GetPadding(PhysicalEdge edge) => _padding[(int)edge];
    public void SetPadding(PhysicalEdge edge, float value) => _padding[(int)edge] = value;
}

[InlineArray(8)]
internal struct CachedMeasurementCache
{
    private CachedMeasurement _element;

    public static CachedMeasurementCache Create()
    {
        var cache = new CachedMeasurementCache();
        for (int i = 0; i < 8; i++)
        {
            cache[i] = new CachedMeasurement();
        }
        return cache;
    }
}
