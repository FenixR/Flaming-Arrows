using FlamingArrow.Items;
using Xunit;

namespace FlamingArrow.Tests;

public class ItemFlamingArrowTests
{
    [Theory]
    [InlineData("arrow-linen-lit-steel", "linen", true, "steel")]
    [InlineData("arrow-straw-unlit-flint", "straw", false, "flint")]
    [InlineData("arrow-resin-lit-meteoriciron", "resin", true, "meteoriciron")]
    public void ParseVariant_ExtractsFuelStateMaterial(string path, string expectedFuel, bool expectedLit, string expectedMaterial)
    {
        bool ok = ItemFlamingArrow.TryParseVariant(path, out string fuel, out bool isLit, out string material);

        Assert.True(ok);
        Assert.Equal(expectedFuel, fuel);
        Assert.Equal(expectedLit, isLit);
        Assert.Equal(expectedMaterial, material);
    }

    [Theory]
    [InlineData("")]
    [InlineData("arrow-copper")]
    [InlineData("torch-basic-lit-up")]
    [InlineData("arrow-coal-lit-steel")]
    [InlineData("arrow-straw-lit-obsidian")]
    public void TryParseVariant_RejectsInvalidOrUnsupportedCodes(string path)
    {
        bool ok = ItemFlamingArrow.TryParseVariant(path, out _, out _, out _);
        Assert.False(ok);
    }

    [Theory]
    [InlineData(48.0, 12.0, 36.0)]
    [InlineData(48.0, 0.0, 48.0)]
    [InlineData(48.0, -5.0, 48.0)]
    [InlineData(48.0, 60.0, 0.0)]
    public void ComputeTransitionedHoursFromRemaining_ClampsToZeroToBurnHours(double burnHours, double remaining, double expectedTransitioned)
    {
        double transitioned = ItemFlamingArrow.ComputeTransitionedHoursFromRemaining(burnHours, remaining);
        Assert.Equal(expectedTransitioned, transitioned, precision: 4);
    }
}
