using System;
using System.Collections.Generic;
using FlamingArrow.Domain;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace FlamingArrow.Entities;

public class EntityBehaviorEmbeddedArrowheads : EntityBehavior, IHarvestableDrops
{
    public const string BehaviorCode = "flamingarrow_embeddedarrowheads";
    public const string AttributeKey = "flamingarrowEmbeddedHeads";

    public EntityBehaviorEmbeddedArrowheads(Entity entity) : base(entity)
    {
    }

    public override string PropertyName() => BehaviorCode;

    public static void AddArrowhead(Entity? target, string material)
    {
        if (target == null || string.IsNullOrEmpty(material))
        {
            return;
        }

        string[] existing = (target.WatchedAttributes[AttributeKey] as StringArrayAttribute)?.value ?? Array.Empty<string>();
        var updated = new string[existing.Length + 1];
        Array.Copy(existing, updated, existing.Length);
        updated[existing.Length] = material;
        target.WatchedAttributes.SetStringArray(AttributeKey, updated);

        if (target.GetBehavior<EntityBehaviorEmbeddedArrowheads>() == null)
        {
            target.AddBehavior(new EntityBehaviorEmbeddedArrowheads(target));
        }
    }

    public static Dictionary<string, int> GroupMaterials(IEnumerable<string> materials)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string mat in materials)
        {
            if (string.IsNullOrEmpty(mat))
            {
                continue;
            }
            counts[mat] = counts.TryGetValue(mat, out int c) ? c + 1 : 1;
        }
        return counts;
    }

    public static ItemStack[] PopArrowheadStacks(Entity? entity, IWorldAccessor? world)
    {
        if (entity == null || world == null)
        {
            return Array.Empty<ItemStack>();
        }

        string[]? stored = (entity.WatchedAttributes[AttributeKey] as StringArrayAttribute)?.value;
        if (stored == null || stored.Length == 0)
        {
            return Array.Empty<ItemStack>();
        }

        entity.WatchedAttributes.RemoveAttribute(AttributeKey);
        var grouped = GroupMaterials(stored);
        var stacks = new List<ItemStack>(grouped.Count);

        foreach (var kvp in grouped)
        {
            Item? arrowhead = world.GetItem(new AssetLocation(ArrowConstants.VanillaArrowheadCode(kvp.Key)));
            if (arrowhead != null)
            {
                stacks.Add(new ItemStack(arrowhead, kvp.Value));
            }
        }

        return stacks.ToArray();
    }

    public ItemStack[] GetHarvestableDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer)
    {
        return PopArrowheadStacks(entity, world);
    }
}
