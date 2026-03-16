using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class ConfigTests
{
    [Fact]
    public void Default_PointScaleFactor_IsOne()
    {
        var config = new Config();
        Assert.Equal(1f, config.PointScaleFactor);
    }

    [Fact]
    public void SetPointScaleFactor()
    {
        var config = new Config { PointScaleFactor = 2f };
        Assert.Equal(2f, config.PointScaleFactor);
    }

    [Fact]
    public void SetErrata_UpdatesVersion()
    {
        var config = new Config();
        var v1 = config.Version;
        config.Errata = Errata.Classic;
        Assert.NotEqual(v1, config.Version);
    }

    [Fact]
    public void UseWebDefaults_DefaultFalse()
    {
        var config = new Config();
        Assert.False(config.UseWebDefaults);
    }

    [Fact]
    public void ExperimentalFeature_DefaultDisabled()
    {
        var config = new Config();
        Assert.False(config.IsExperimentalFeatureEnabled(ExperimentalFeature.WebFlexBasis));
    }

    [Fact]
    public void ExperimentalFeature_CanEnable()
    {
        var config = new Config();
        config.SetExperimentalFeatureEnabled(ExperimentalFeature.WebFlexBasis, true);
        Assert.True(config.IsExperimentalFeatureEnabled(ExperimentalFeature.WebFlexBasis));
    }

    [Fact]
    public void ConfigUpdateInvalidatesLayout_WhenPointScaleChanges()
    {
        var a = new Config { PointScaleFactor = 1f };
        var b = new Config { PointScaleFactor = 2f };
        Assert.True(Config.ConfigUpdateInvalidatesLayout(a, b));
    }

    [Fact]
    public void ConfigUpdateInvalidatesLayout_SameConfig_ReturnsFalse()
    {
        var a = new Config();
        var b = new Config();
        Assert.False(Config.ConfigUpdateInvalidatesLayout(a, b));
    }
}
