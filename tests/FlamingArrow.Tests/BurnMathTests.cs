using FlamingArrow.Domain;
using Xunit;

namespace FlamingArrow.Tests;

public class BurnMathTests
{
    [Fact]
    public void IsBurnExpired_TrueWhenReloadedPastEndTotalHours()
    {
        double end = BurnMath.ComputeEndTotalHours(100.0, 24.0);
        Assert.Equal(124.0, end);

        Assert.False(BurnMath.IsBurnExpired(123.9, end));
        Assert.True(BurnMath.IsBurnExpired(124.0, end));
        Assert.True(BurnMath.IsBurnExpired(125.0, end));

        Assert.Equal(0.0, BurnMath.ComputeRemainingHours(125.0, end));
        Assert.Equal(12.0, BurnMath.ComputeRemainingHours(112.0, end));
    }

    [Theory]
    [InlineData(true, false, 0f, 0.5f, true)]
    [InlineData(false, false, 0.9f, 0.5f, false)]
    [InlineData(false, true, 0.49f, 0.5f, false)]
    [InlineData(false, true, 0.5f, 0.5f, true)]
    [InlineData(false, true, 0.09f, 0.1f, false)]
    [InlineData(false, true, 0.1f, 0.1f, true)]
    [InlineData(false, true, 0.8f, 0.5f, true)]
    public void ShouldExtinguish_CoversWaterAndSkyExposedRainOnly(
        bool isSwimmingOrInWater,
        bool isSkyExposed,
        float precipitation,
        float threshold,
        bool expected)
    {
        Assert.Equal(expected, BurnMath.ShouldExtinguish(isSwimmingOrInWater, isSkyExposed, precipitation, threshold));
    }
}
