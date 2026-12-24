using System;
using System.Collections.Generic;
using FlamingArrow.Domain;

namespace FlamingArrow.Config;

public sealed class FuelConfig
{
    public double BurnHours { get; set; }
    public byte[] LightHsv { get; set; } = Array.Empty<byte>();
    public byte[] HeldLightHsv { get; set; } = Array.Empty<byte>();
    public double DotDurationSeconds { get; set; }
    public float DotDamagePerSecond { get; set; }

    public FuelConfig Clone() => new FuelConfig
    {
        BurnHours = BurnHours,
        LightHsv = (byte[])LightHsv.Clone(),
        HeldLightHsv = (byte[])HeldLightHsv.Clone(),
        DotDurationSeconds = DotDurationSeconds,
        DotDamagePerSecond = DotDamagePerSecond
    };
}

public sealed class FlamingArrowConfig
{
    public Dictionary<string, FuelConfig> Fuels { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public float AutoLightRadius { get; set; } = 2.5f;
    // WeatherSystemBase.GetPrecipitation() returns rainCloudness - 0.5f (range 0..0.5).
    public float RainExtinguishThreshold { get; set; } = 0.1f;
    public bool EnableBowDrawAutoLight { get; set; } = true;
    public bool AllowIgnitableBlockLighting { get; set; } = true;
    public bool AllowBlockIgnition { get; set; } = true;

    public static FlamingArrowConfig CreateDefault() => new FlamingArrowConfig
    {
        AutoLightRadius = 2.5f,
        RainExtinguishThreshold = 0.1f,
        EnableBowDrawAutoLight = true,
        AllowIgnitableBlockLighting = true,
        AllowBlockIgnition = true,
        Fuels = CreateDefaultFuels()
    };

    private static Dictionary<string, FuelConfig> CreateDefaultFuels() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["straw"] = new FuelConfig
        {
            BurnHours = 24.0,
            LightHsv = new byte[] { 4, 4, 12 },
            HeldLightHsv = new byte[] { 4, 4, 8 },
            DotDurationSeconds = 4.0,
            DotDamagePerSecond = 1.0f
        },
        ["linen"] = new FuelConfig
        {
            BurnHours = 48.0,
            LightHsv = new byte[] { 4, 4, 14 },
            HeldLightHsv = new byte[] { 4, 4, 10 },
            DotDurationSeconds = 8.0,
            DotDamagePerSecond = 1.5f
        },
        ["resin"] = new FuelConfig
        {
            BurnHours = 96.0,
            LightHsv = new byte[] { 4, 4, 15 },
            HeldLightHsv = new byte[] { 4, 4, 11 },
            DotDurationSeconds = 14.0,
            DotDamagePerSecond = 2.25f
        }
    };

    public FuelConfig GetFuel(string fuel)
    {
        if (Fuels != null && Fuels.TryGetValue(fuel, out var cfg) && cfg != null)
        {
            return cfg;
        }

        var defaults = CreateDefaultFuels();
        return defaults.TryGetValue(fuel, out var def) ? def : defaults["straw"];
    }

    public void ValidateAndClamp(out List<string> warnings)
    {
        warnings = new List<string>();
        AutoLightRadius = ClampFloat(AutoLightRadius, 0.5f, 8.0f, nameof(AutoLightRadius), warnings);
        RainExtinguishThreshold = ClampFloat(RainExtinguishThreshold, 0.05f, 1.0f, nameof(RainExtinguishThreshold), warnings);

        var defaults = CreateDefaultFuels();
        if (Fuels == null)
        {
            warnings.Add("Fuels dictionary was null; restored defaults.");
            Fuels = defaults;
            return;
        }

        foreach (string fuelName in ArrowConstants.SupportedFuels)
        {
            ValidateFuelEntry(fuelName, defaults[fuelName], warnings);
        }
    }

    private static float ClampFloat(float value, float min, float max, string label, List<string> warnings)
    {
        float clamped = !float.IsFinite(value) ? min : Math.Clamp(value, min, max);
        if (Math.Abs(clamped - value) > 0.0001f || !float.IsFinite(value))
        {
            warnings.Add($"{label} ({value}) clamped to [{min}, {max}] -> {clamped}.");
        }

        return clamped;
    }

    private void ValidateFuelEntry(string fuelName, FuelConfig fallback, List<string> warnings)
    {
        if (!Fuels.TryGetValue(fuelName, out var entry) || entry == null)
        {
            warnings.Add($"Missing fuel config for '{fuelName}'; using default.");
            Fuels[fuelName] = fallback.Clone();
            return;
        }

        if (!double.IsFinite(entry.BurnHours) || entry.BurnHours < 0.05)
        {
            warnings.Add($"Fuels['{fuelName}'].BurnHours ({entry.BurnHours}) clamped to >= 0.05.");
            entry.BurnHours = 0.05;
        }

        if (!double.IsFinite(entry.DotDurationSeconds) || entry.DotDurationSeconds < 0.0)
        {
            warnings.Add($"Fuels['{fuelName}'].DotDurationSeconds ({entry.DotDurationSeconds}) clamped to >= 0.");
            entry.DotDurationSeconds = 0.0;
        }

        if (!float.IsFinite(entry.DotDamagePerSecond) || entry.DotDamagePerSecond < 0.0f)
        {
            warnings.Add($"Fuels['{fuelName}'].DotDamagePerSecond ({entry.DotDamagePerSecond}) clamped to >= 0.");
            entry.DotDamagePerSecond = 0.0f;
        }

        entry.LightHsv = ClampHsv(entry.LightHsv, fallback.LightHsv, minV: 1, maxV: 31, $"Fuels['{fuelName}'].LightHsv", warnings);
        entry.HeldLightHsv = ClampHsv(entry.HeldLightHsv, fallback.HeldLightHsv, minV: 0, maxV: 31, $"Fuels['{fuelName}'].HeldLightHsv", warnings);
    }

    private static byte[] ClampHsv(byte[]? actual, byte[] fallback, byte minV, byte maxV, string label, List<string> warnings)
    {
        if (actual == null || actual.Length != 3)
        {
            warnings.Add($"{label} was invalid length; restored default [{fallback[0]}, {fallback[1]}, {fallback[2]}].");
            return (byte[])fallback.Clone();
        }

        byte h = Math.Clamp(actual[0], (byte)0, (byte)63);
        byte s = Math.Clamp(actual[1], (byte)0, (byte)7);
        byte v = Math.Clamp(actual[2], minV, maxV);
        if (h != actual[0] || s != actual[1] || v != actual[2])
        {
            warnings.Add($"{label} [{actual[0]}, {actual[1]}, {actual[2]}] clamped to [{h}, {s}, {v}].");
        }

        return new[] { h, s, v };
    }
}
