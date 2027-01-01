using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FlamingArrow.Domain;
using Xunit;

namespace FlamingArrow.Tests.InGame;

[Collection("InGame")]
[Trait("Category", "InGame")]
public sealed class FlamingArrowInGameTests
{
    private readonly VsDebugSessionFixture _session;

    public FlamingArrowInGameTests(VsDebugSessionFixture session)
    {
        _session = session;
    }

    [InGameFact]
    public async Task AllSixtyWrappedArrowItems_AreRegistered()
    {
        using var doc = await _session.InspectAsync("codes", new
        {
            domain = ArrowConstants.ModId,
            kind = "item",
            limit = 100
        });

        var root = doc.RootElement;
        var codes = root.GetProperty("codes")
            .EnumerateArray()
            .Select(e => e.GetProperty("code").GetString()!)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(60, codes.Count);
        foreach (var material in ArrowConstants.SupportedMaterials)
        {
            foreach (var fuel in ArrowConstants.SupportedFuels)
            {
                Assert.Contains(ArrowConstants.ItemCode(fuel, "unlit", material), codes);
                Assert.Contains(ArrowConstants.ItemCode(fuel, "lit", material), codes);
            }
        }
    }

    [InGameFact]
    public async Task GridRecipes_AreRegisteredForAllFuelTiers()
    {
        using var doc = await _session.InspectAsync("recipes", new
        {
            domain = ArrowConstants.ModId,
            kind = "grid",
            limit = 100
        });

        var outputs = doc.RootElement.GetProperty("recipes")
            .EnumerateArray()
            .Select(r => r.GetProperty("output").GetString()!)
            .ToHashSet(StringComparer.Ordinal);

        Assert.True(outputs.Count >= 30, $"Expected at least 30 fuel-wrapped arrow grid recipes, found {outputs.Count}.");
        foreach (var fuel in ArrowConstants.SupportedFuels)
        {
            Assert.Contains(ArrowConstants.ItemCode(fuel, "unlit", "flint"), outputs);
            Assert.Contains(ArrowConstants.ItemCode(fuel, "unlit", "steel"), outputs);
        }
    }

    [InGameFact]
    public async Task SessionLogs_ContainZeroTargetModErrors()
    {
        var logs = await _session.GetLogsAsync();
        Assert.DoesNotContain("[Error] [flamingarrow]", logs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("[Fatal] [flamingarrow]", logs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", logs, StringComparison.OrdinalIgnoreCase);
    }

    [InGameFact]
    public async Task HandbookEntry_OpensWithoutRawSlugs_WhenClientMode()
    {
        if (!string.Equals(_session.Mode, "client", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await _session.InteractAsync("open_gui", new
        {
            gui = "handbook",
            page = "flamingarrow:guide-flamingarrows"
        });

        using var doc = await _session.InteractAsync("read_gui");
        var text = doc.RootElement.GetRawText();

        Assert.Contains("Flaming Arrows", text, StringComparison.Ordinal);
        Assert.DoesNotContain("guide-flamingarrows-", text, StringComparison.Ordinal);
    }
}
