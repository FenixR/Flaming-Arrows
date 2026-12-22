using System.Linq;
using FlamingArrow.Domain;
using Xunit;

namespace FlamingArrow.Tests;

public class ArrowConstantsTests
{
    [Fact]
    public void SupportedMaterials_ContainsExactlyTenExpectedMaterials()
    {
        var expected = new[]
        {
            "flint", "copper", "tinbronze", "bismuthbronze", "blackbronze",
            "gold", "silver", "iron", "meteoriciron", "steel"
        };

        Assert.Equal(10, ArrowConstants.SupportedMaterials.Count);
        foreach (var mat in expected)
        {
            Assert.Contains(mat, ArrowConstants.SupportedMaterials);
        }

        Assert.DoesNotContain("crude", ArrowConstants.SupportedMaterials);
        Assert.DoesNotContain("erel", ArrowConstants.SupportedMaterials);
        Assert.DoesNotContain("bone", ArrowConstants.SupportedMaterials);
        Assert.DoesNotContain("obsidian", ArrowConstants.SupportedMaterials);
    }

    [Fact]
    public void SupportedFuels_ContainsStrawLinenResin()
    {
        Assert.Equal(new[] { "straw", "linen", "resin" }, ArrowConstants.SupportedFuels.ToArray());
    }

    [Theory]
    [InlineData("flint", -0.5f, 0.25f)]
    [InlineData("copper", 0f, 0.15f)]
    [InlineData("tinbronze", 1f, 0.125f)]
    [InlineData("bismuthbronze", 1f, 0.125f)]
    [InlineData("blackbronze", 1.5f, 0.1f)]
    [InlineData("gold", 1f, 0.15f)]
    [InlineData("silver", 1f, 0.15f)]
    [InlineData("iron", 2f, 0.1f)]
    [InlineData("meteoriciron", 2.25f, 0.1f)]
    [InlineData("steel", 2.5f, 0.07f)]
    public void BaseDamage_And_BreakChance_MatchVanillaArrowJson(string material, float expectedDamage, float expectedBreakChance)
    {
        Assert.Equal(expectedDamage, ArrowConstants.GetBaseDamage(material));
        Assert.Equal(expectedBreakChance, ArrowConstants.GetBreakChance(material));
    }

    [Fact]
    public void CodeBuilders_ProduceExplicitDomainPrefixedCodes()
    {
        Assert.Equal("flamingarrow:arrow-linen-lit-steel", ArrowConstants.ItemCode("linen", "lit", "steel"));
        Assert.Equal("flamingarrow:flamingarrow-resin-iron", ArrowConstants.EntityCode("resin", "iron"));
        Assert.Equal("flamingarrow:charredarrow-copper", ArrowConstants.CharredEntityCode("copper"));
        Assert.Equal("game:arrowhead-flint", ArrowConstants.VanillaArrowheadCode("flint"));
    }
}
