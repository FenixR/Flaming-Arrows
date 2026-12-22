using System;
using System.IO;
using System.Linq;
using FlamingArrow.Domain;
using Newtonsoft.Json.Linq;
using Xunit;

namespace FlamingArrow.Tests;

public class AssetContractTests
{
    private static string RepoRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "FlamingArrow.csproj")))
            {
                dir = dir.Parent;
            }
            return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate FlamingArrow.csproj");
        }
    }

    private static string ReadAssetText(string relativePath)
    {
        string path = Path.Combine(RepoRoot, relativePath);
        Assert.True(File.Exists(path), $"Expected asset file missing: {relativePath}");
        return File.ReadAllText(path);
    }

    private static JObject LoadJsonObject(string relativePath) => JObject.Parse(ReadAssetText(relativePath));

    private static JArray LoadJsonArray(string relativePath) => JArray.Parse(ReadAssetText(relativePath));

    [Fact]
    public void FlamingArrowItemJson_Has10Materials_3Fuels_ArrowTag_AndExplicitDomains()
    {
        var item = LoadJsonObject(Path.Combine("assets", "flamingarrow", "itemtypes", "tool", "flamingarrow.json"));

        Assert.Equal("arrow", item["code"]?.Value<string>());
        Assert.Equal("ItemFlamingArrow", item["class"]?.Value<string>());

        var tags = item["tags"]?.Values<string>().ToArray();
        Assert.NotNull(tags);
        Assert.Contains("arrow", tags!);

        var variantGroups = (JArray?)item["variantgroups"];
        Assert.NotNull(variantGroups);
        Assert.Equal(3, variantGroups!.Count);

        var fuels = variantGroups[0]["states"]!.Values<string>().Select(s => s!).ToArray();
        var states = variantGroups[1]["states"]!.Values<string>().Select(s => s!).ToArray();
        var materials = variantGroups[2]["states"]!.Values<string>().Select(s => s!).ToArray();

        Assert.Equal(ArrowConstants.SupportedFuels, fuels);
        Assert.Equal(new[] { "unlit", "lit" }, states);
        Assert.Equal(ArrowConstants.SupportedMaterials, materials);

        var maxStack = (JObject?)item["maxstacksizeByType"];
        Assert.NotNull(maxStack);
        Assert.Equal(1, maxStack!["*-lit-*"]?.Value<int>());
        Assert.Equal(64, maxStack["*-unlit-*"]?.Value<int>());

        var attrs = (JObject?)item["attributes"];
        Assert.NotNull(attrs);
        var entityCode = attrs!["arrowEntityCodeByType"]?["*"]?.Value<string>();
        Assert.NotNull(entityCode);
        Assert.StartsWith("flamingarrow:", entityCode!);

        var textures = (JObject?)item["texturesByType"];
        Assert.NotNull(textures);
        Assert.NotNull(textures!["*-lit-flint"]);
        Assert.NotNull(textures["*-lit-*"]);
        Assert.NotNull(textures["*-straw-*-flint"]);
        Assert.NotNull(textures["*-linen-*-flint"]);
        Assert.NotNull(textures["*-resin-*-flint"]);

        var shapes = (JObject?)item["shapeByType"];
        Assert.NotNull(shapes);
        Assert.NotNull(shapes!["*-lit-*"]);
    }

    [Fact]
    public void ProjectileEntities_HaveNoDespawnBehavior_AndMatchVanillaPhysics()
    {
        var flaming = LoadJsonObject(Path.Combine("assets", "flamingarrow", "entities", "nonliving", "projectile", "flamingarrow.json"));
        var charred = LoadJsonObject(Path.Combine("assets", "flamingarrow", "entities", "nonliving", "projectile", "charredarrow.json"));
        var charredShape = LoadJsonObject(Path.Combine("assets", "flamingarrow", "shapes", "entity", "nonliving", "projectile", "charredarrow-copper.json"));
        Assert.Contains(charredShape["elements"]!, el => el["name"]?.Value<string>() == "CharredShaft");

        Assert.Equal("EntityFlamingArrow", flaming["class"]?.Value<string>());
        Assert.Equal("EntityCharredArrow", charred["class"]?.Value<string>());

        foreach (var entity in new[] { flaming, charred })
        {
            var serverBehaviors = (JArray?)entity["server"]?["behaviors"];
            Assert.NotNull(serverBehaviors);
            Assert.DoesNotContain(serverBehaviors!, b => b["code"]?.Value<string>() == "despawn");

            var physics = entity["behaviorConfigs"]?["passivephysics"];
            Assert.NotNull(physics);
            Assert.Equal(0.75, physics!["gravityFactor"]?.Value<double>());
            Assert.Equal(0.25, physics["airDragFactor"]?.Value<double>());
            Assert.Equal(1.0, physics["groundDragFactor"]?.Value<double>());
        }
    }

    [Fact]
    public void GridRecipes_MatchStrawLinenResinSpec()
    {
        var recipes = LoadJsonArray(Path.Combine("assets", "flamingarrow", "recipes", "grid", "flamingarrow.json"));
        Assert.Equal(3, recipes.Count);

        foreach (var r in recipes)
        {
            Assert.True(r["shapeless"]?.Value<bool>() == true);
            var allowed = r["ingredients"]?["A"]?["allowedVariants"]?.Values<string>().Select(s => s!).ToArray();
            Assert.Equal(ArrowConstants.SupportedMaterials, allowed);
        }

        Assert.Equal("game:drygrass", recipes[0]["ingredients"]?["F"]?["code"]?.Value<string>());
        Assert.Equal(1, recipes[0]["output"]?["quantity"]?.Value<int>());

        Assert.Equal("game:cloth-*", recipes[1]["ingredients"]?["C"]?["code"]?.Value<string>());
        Assert.Equal("game:fat", recipes[1]["ingredients"]?["F"]?["code"]?.Value<string>());
        Assert.Equal(4, recipes[1]["output"]?["quantity"]?.Value<int>());

        Assert.Equal("game:resin", recipes[2]["ingredients"]?["F"]?["code"]?.Value<string>());
        Assert.Equal(1, recipes[2]["output"]?["quantity"]?.Value<int>());
    }
}
