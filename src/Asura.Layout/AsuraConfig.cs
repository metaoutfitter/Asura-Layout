using System;

namespace Asura.Layout;

using Asura.Layout.Core.Config;

public sealed class AsuraConfig : IDisposable
{
    internal Config Internal { get; }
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

    public void Dispose()
    {
        _disposed = true;
    }
}
