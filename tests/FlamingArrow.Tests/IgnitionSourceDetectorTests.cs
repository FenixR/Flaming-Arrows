using FlamingArrow.Systems;
using Xunit;

namespace FlamingArrow.Tests;

public class IgnitionSourceDetectorTests
{
    [Theory]
    [InlineData(true, "flamingarrow:arrow-straw-lit-flint", true, "lit", false)]
    [InlineData(true, "flamingarrow:arrow-resin-lit-steel", true, "lit", false)]
    [InlineData(false, "flamingarrow:arrow-linen-lit-copper", true, "lit", false)]
    public void IsOpenFireOffhandItem_FalseForLitFlamingArrow(
        bool isFlamingArrowType,
        string code,
        bool hasOpenFireTag,
        string stateVariant,
        bool expected)
    {
        bool actual = IgnitionSourceDetector.IsOpenFireOffhandItem(
            isFlamingArrowType,
            code,
            isTorchType: false,
            stateVariant: stateVariant,
            hasOpenFireTag: hasOpenFireTag);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("game:torch-basic-lit-up", true, "lit", false, true)]
    [InlineData("game:torch-basic-extinct-up", true, "extinct", false, false)]
    [InlineData("game:torch-basic-burnedout-up", true, "burnedout", false, false)]
    [InlineData("game:lantern-copper-up", false, null, true, true)]
    [InlineData("game:stick", false, null, false, false)]
    public void IsOpenFireOffhandItem_TrueForLitTorchOrOpenFireBlock(
        string code,
        bool isTorchType,
        string? stateVariant,
        bool hasOpenFireTag,
        bool expected)
    {
        bool actual = IgnitionSourceDetector.IsOpenFireOffhandItem(
            isFlamingArrowType: false,
            code: code,
            isTorchType: isTorchType,
            stateVariant: stateVariant,
            hasOpenFireTag: hasOpenFireTag);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("fire", true)]
    [InlineData("firepit-cold", false)]
    [InlineData("firepit-extinct", false)]
    [InlineData("firepit-construct1", false)]
    [InlineData("firepit-lit", false)]
    [InlineData("fireclay", false)]
    [InlineData("firewood", false)]
    [InlineData(null, false)]
    public void IsWorldFireBlock_MatchesOnlyFireBlock(string? codePath, bool expected)
    {
        Assert.Equal(expected, IgnitionSourceDetector.IsWorldFireBlock(codePath));
    }
}
