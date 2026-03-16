namespace Asura.Layout.Core.Config;

using System.Collections.Generic;
using Asura.Layout.Core.Enums;

internal sealed class Config
{
    private bool _useWebDefaults;
    private uint _version;
    private readonly HashSet<ExperimentalFeature> _experimentalFeatures = new();
    private Errata _errata = Errata.None;
    private float _pointScaleFactor = 1f;

    // Logger delegate (matching Yoga's pattern)
    public delegate void LoggerFunc(Config config, LogLevel level, string message);
#nullable enable
    public LoggerFunc? Logger { get; set; }
#nullable restore

    public bool UseWebDefaults
    {
        get => _useWebDefaults;
        set { _useWebDefaults = value; _version++; }
    }

    public uint Version => _version;

    public Errata Errata
    {
        get => _errata;
        set { _errata = value; _version++; }
    }

    public float PointScaleFactor
    {
        get => _pointScaleFactor;
        set { _pointScaleFactor = value; _version++; }
    }

    public bool HasErrata(Errata errata) => (_errata & errata) != Errata.None;

    public void SetExperimentalFeatureEnabled(ExperimentalFeature feature, bool enabled)
    {
        if (enabled) _experimentalFeatures.Add(feature);
        else _experimentalFeatures.Remove(feature);
        _version++;
    }

    public bool IsExperimentalFeatureEnabled(ExperimentalFeature feature) =>
        _experimentalFeatures.Contains(feature);

    public static bool ConfigUpdateInvalidatesLayout(Config oldConfig, Config newConfig) =>
        oldConfig.PointScaleFactor != newConfig.PointScaleFactor ||
        oldConfig.Errata != newConfig.Errata ||
        !oldConfig._experimentalFeatures.SetEquals(newConfig._experimentalFeatures);

    // Static default config
    private static readonly Config s_default = new();
    public static Config Default => s_default;
}
