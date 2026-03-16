using System;

namespace Asura.Layout;

using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Memory;

public sealed class AsuraConfig : IDisposable
{
    internal Config Internal { get; }
    internal NodePool Pool { get; } = new();
    private bool _disposed;

    public AsuraConfig()
    {
        Internal = new Config();
    }

    public float PointScaleFactor
    {
        get => Internal.PointScaleFactor;
        set => Internal.PointScaleFactor = value;
    }

    public bool UseWebDefaults
    {
        get => Internal.UseWebDefaults;
        set => Internal.UseWebDefaults = value;
    }

    public void SetExperimentalFeatureEnabled(ExperimentalFeature feature, bool enabled)
    {
        Internal.SetExperimentalFeatureEnabled(feature, enabled);
    }

    public void Dispose()
    {
        _disposed = true;
    }
}
