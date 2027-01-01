using System.Collections.Generic;
using FlamingArrow.Config;
using FlamingArrow.Systems;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Datastructures;
using Xunit;

namespace FlamingArrow.Tests;

public class FlamingArrowConfigTests
{
    [Fact]
    public void CreateDefault_MatchesTorchAnchoredDefaults()
    {
        var cfg = FlamingArrowConfig.CreateDefault();

        var straw = cfg.GetFuel("straw");
        Assert.Equal(24.0, straw.BurnHours);
        Assert.Equal(new byte[] { 4, 4, 12 }, straw.LightHsv);
        Assert.Equal(new byte[] { 4, 4, 8 }, straw.HeldLightHsv);
        Assert.Equal(4.0, straw.DotDurationSeconds);
        Assert.Equal(1.0f, straw.DotDamagePerSecond);

        var linen = cfg.GetFuel("linen");
        Assert.Equal(48.0, linen.BurnHours);
        Assert.Equal(new byte[] { 4, 4, 14 }, linen.LightHsv);
        Assert.Equal(new byte[] { 4, 4, 10 }, linen.HeldLightHsv);
        Assert.Equal(8.0, linen.DotDurationSeconds);
        Assert.Equal(1.5f, linen.DotDamagePerSecond);

        var resin = cfg.GetFuel("resin");
        Assert.Equal(96.0, resin.BurnHours);
        Assert.Equal(new byte[] { 4, 4, 15 }, resin.LightHsv);
        Assert.Equal(new byte[] { 4, 4, 11 }, resin.HeldLightHsv);
        Assert.Equal(14.0, resin.DotDurationSeconds);
        Assert.Equal(2.25f, resin.DotDamagePerSecond);

        Assert.Equal(2.5f, cfg.AutoLightRadius);
        Assert.Equal(0.1f, cfg.RainExtinguishThreshold);
        Assert.True(cfg.EnableBowDrawAutoLight);
        Assert.True(cfg.AllowIgnitableBlockLighting);
        Assert.True(cfg.AllowBlockIgnition);
    }

    [Fact]
    public void ValidateAndClamp_ClampsOutOfRangeAndMissingFuels_WithWarnings()
    {
        var cfg = new FlamingArrowConfig
        {
            AutoLightRadius = 99f,
            RainExtinguishThreshold = 0f,
            Fuels = new Dictionary<string, FuelConfig>
            {
                ["straw"] = new FuelConfig
                {
                    BurnHours = -5.0,
                    LightHsv = new byte[] { 99, 0, 50 },
                    HeldLightHsv = new byte[] { 4, 4, 99 },
                    DotDurationSeconds = -2.0,
                    DotDamagePerSecond = -1.0f
                }
            }
        };

        cfg.ValidateAndClamp(out var warnings);

        Assert.NotEmpty(warnings);
        Assert.Equal(8.0f, cfg.AutoLightRadius);
        Assert.Equal(0.05f, cfg.RainExtinguishThreshold);

        var straw = cfg.GetFuel("straw");
        Assert.True(straw.BurnHours > 0.05 || straw.BurnHours == 0.05);
        Assert.InRange(straw.LightHsv[0], (byte)0, (byte)63);
        Assert.InRange(straw.LightHsv[2], (byte)1, (byte)31);
        Assert.InRange(straw.HeldLightHsv[2], (byte)0, (byte)31);
        Assert.Equal(0.0, straw.DotDurationSeconds);
        Assert.Equal(0.0f, straw.DotDamagePerSecond);

        // Missing fuels populated with defaults
        Assert.Equal(48.0, cfg.GetFuel("linen").BurnHours);
        Assert.Equal(96.0, cfg.GetFuel("resin").BurnHours);
    }

    [Fact]
    public void ValidateAndClamp_ClampsPositiveInfinity()
    {
        var cfg = FlamingArrowConfig.CreateDefault();
        cfg.AutoLightRadius = float.PositiveInfinity;
        cfg.GetFuel("straw").BurnHours = double.PositiveInfinity;
        cfg.GetFuel("straw").DotDamagePerSecond = float.PositiveInfinity;

        cfg.ValidateAndClamp(out var warnings);

        Assert.Equal(0.5f, cfg.AutoLightRadius);
        Assert.Equal(0.05, cfg.GetFuel("straw").BurnHours);
        Assert.Equal(0.0f, cfg.GetFuel("straw").DotDamagePerSecond);
        Assert.Equal(3, warnings.Count);
    }

    [Fact]
    public void SyncedConfig_EncodesSafelyForWorldConfigToJsonTokenAndRoundTrips()
    {
        var cfg = FlamingArrowConfig.CreateDefault();
        cfg.AutoLightRadius = 3.5f;
        cfg.AllowBlockIgnition = false;

        string encoded = FlamingArrowModSystem.EncodeSyncedConfig(cfg);
        Assert.DoesNotContain("\"", encoded);
        Assert.DoesNotContain("\\", encoded);

        var tree = new TreeAttribute();
        tree.SetString("flamingarrow.config", encoded);
        var parsedTree = JToken.Parse(tree.ToJsonToken());
        Assert.Equal(encoded, parsedTree["flamingarrow.config"]?.Value<string>());

        var decoded = FlamingArrowModSystem.DecodeSyncedConfig(encoded);
        Assert.NotNull(decoded);
        Assert.Equal(3.5f, decoded!.AutoLightRadius);
        Assert.False(decoded.AllowBlockIgnition);
        Assert.Equal(96.0, decoded.GetFuel("resin").BurnHours);
    }

    [Fact]
    public void DecodeSyncedConfig_AcceptsLegacyRawJson_AndRejectsInvalidInput()
    {
        var cfg = FlamingArrowConfig.CreateDefault();
        cfg.RainExtinguishThreshold = 0.2f;
        string legacyJson = JsonConvert.SerializeObject(cfg);

        var decoded = FlamingArrowModSystem.DecodeSyncedConfig(legacyJson);
        Assert.NotNull(decoded);
        Assert.Equal(0.2f, decoded!.RainExtinguishThreshold);

        Assert.Null(FlamingArrowModSystem.DecodeSyncedConfig(""));
        Assert.Null(FlamingArrowModSystem.DecodeSyncedConfig("not-valid-base64!!!"));
        Assert.Null(FlamingArrowModSystem.DecodeSyncedConfig("{broken json"));
    }
}
