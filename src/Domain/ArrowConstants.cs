using System;
using System.Collections.Generic;

namespace FlamingArrow.Domain;

public static class ArrowConstants
{
    public const string ModId = "flamingarrow";

    public static readonly IReadOnlyList<string> SupportedMaterials = new[]
    {
        "flint",
        "copper",
        "tinbronze",
        "bismuthbronze",
        "blackbronze",
        "gold",
        "silver",
        "iron",
        "meteoriciron",
        "steel"
    };

    public static readonly IReadOnlyList<string> SupportedFuels = new[]
    {
        "straw",
        "linen",
        "resin"
    };

    private static readonly IReadOnlyDictionary<string, float> BaseDamageByMaterial = new Dictionary<string, float>(StringComparer.Ordinal)
    {
        ["flint"] = -0.5f,
        ["copper"] = 0f,
        ["tinbronze"] = 1f,
        ["bismuthbronze"] = 1f,
        ["blackbronze"] = 1.5f,
        ["gold"] = 1f,
        ["silver"] = 1f,
        ["iron"] = 2f,
        ["meteoriciron"] = 2.25f,
        ["steel"] = 2.5f
    };

    private static readonly IReadOnlyDictionary<string, float> BreakChanceByMaterial = new Dictionary<string, float>(StringComparer.Ordinal)
    {
        ["flint"] = 0.25f,
        ["copper"] = 0.15f,
        ["tinbronze"] = 0.125f,
        ["bismuthbronze"] = 0.125f,
        ["blackbronze"] = 0.1f,
        ["gold"] = 0.15f,
        ["silver"] = 0.15f,
        ["iron"] = 0.1f,
        ["meteoriciron"] = 0.1f,
        ["steel"] = 0.07f
    };

    public static float GetBaseDamage(string material) => LookupMaterialValue(BaseDamageByMaterial, material);

    public static float GetBreakChance(string material) => LookupMaterialValue(BreakChanceByMaterial, material);

    private static float LookupMaterialValue(IReadOnlyDictionary<string, float> table, string material)
    {
        if (table.TryGetValue(material, out float value))
        {
            return value;
        }

        throw new ArgumentOutOfRangeException(nameof(material), material, "Unsupported arrow material.");
    }

    public static string ItemCode(string fuel, string state, string material) => $"{ModId}:arrow-{fuel}-{state}-{material}";

    public static string EntityCode(string fuel, string material) => $"{ModId}:flamingarrow-{fuel}-{material}";

    public static string CharredEntityCode(string material) => $"{ModId}:charredarrow-{material}";

    public static string VanillaArrowheadCode(string material) => $"game:arrowhead-{material}";
}
