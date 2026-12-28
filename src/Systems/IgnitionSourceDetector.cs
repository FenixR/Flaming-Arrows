using System;
using FlamingArrow.Items;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace FlamingArrow.Systems;

public static class IgnitionSourceDetector
{
    private static TagSet? _cachedOpenFireTag;
    private static bool _tagLookupAttempted;

    public static void ResetTagCache()
    {
        _cachedOpenFireTag = null;
        _tagLookupAttempted = false;
    }

    public static bool IsOpenFireOffhandItem(
        bool isFlamingArrowType,
        string? code,
        bool isTorchType,
        string? stateVariant,
        bool hasOpenFireTag)
    {
        if (isFlamingArrowType)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(code) && code.StartsWith("flamingarrow:arrow-", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (isTorchType && string.Equals(stateVariant, "lit", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return hasOpenFireTag;
    }

    public static bool IsOffhandOpenFire(EntityAgent? byEntity)
    {
        CollectibleObject? item = byEntity?.LeftHandItemSlot?.Itemstack?.Collectible;
        if (item == null || byEntity?.World?.Api == null)
        {
            return false;
        }

        bool isFlamingArrow = item is ItemFlamingArrow;
        bool isTorch = item is BlockTorch;
        string? stateVariant = null;
        item.Variant?.TryGetValue("state", out stateVariant);

        bool hasOpenFireTag = HasOpenFireTag(byEntity.World.Api, item);
        return IsOpenFireOffhandItem(
            isFlamingArrow,
            item.Code?.ToString(),
            isTorch,
            stateVariant,
            hasOpenFireTag);
    }

    public static bool IsWorldFireBlock(string? codePath)
    {
        return string.Equals(codePath, "fire", StringComparison.OrdinalIgnoreCase);
    }

    public static bool HasNearbyIgnitionBlock(IWorldAccessor? world, EntityAgent? byEntity, float radius, ItemStack? probeStack = null)
    {
        if (world == null || byEntity == null || radius <= 0f)
        {
            return false;
        }

        IBlockAccessor ba = world.BlockAccessor;
        BlockPos center = byEntity.Pos.AsBlockPos;
        int range = (int)Math.Ceiling(radius);
        double maxDistSq = radius * radius;
        Vec3d entityPos = byEntity.Pos.XYZ;
        var dummySlot = new DummySlot(probeStack);

        for (int dx = -range; dx <= range; dx++)
        {
            for (int dy = -range; dy <= range; dy++)
            {
                for (int dz = -range; dz <= range; dz++)
                {
                    BlockPos pos = new BlockPos(center.X + dx, center.Y + dy, center.Z + dz, center.dimension);
                    if (entityPos.SquareDistanceTo(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5) > maxDistSq)
                    {
                        continue;
                    }

                    Block block = ba.GetBlock(pos);
                    if (block.BlockId == 0)
                    {
                        continue;
                    }

                    if (block.Code != null && IsWorldFireBlock(block.Code.Path))
                    {
                        return true;
                    }

                    IIgnitable? ignitable = block.GetInterface<IIgnitable>(world, pos);
                    if (ignitable != null && ignitable.OnTryIgniteStack(byEntity, pos, dummySlot, 0f) != EnumIgniteState.NotIgnitable)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public static bool HasIgnitionSource(EntityAgent? byEntity, float radius, ItemStack? probeStack = null)
    {
        if (byEntity == null)
        {
            return false;
        }

        return IsOffhandOpenFire(byEntity) || HasNearbyIgnitionBlock(byEntity.World, byEntity, radius, probeStack);
    }

    private static bool HasOpenFireTag(ICoreAPI api, CollectibleObject item)
    {
        if (!_tagLookupAttempted)
        {
            _tagLookupAttempted = true;
            if (api.CollectibleTagRegistry.TryCreateTagSet(out TagSet tagSet, "has-open-fire") == TagRegistryError.None)
            {
                _cachedOpenFireTag = tagSet;
            }
        }

        return _cachedOpenFireTag.HasValue && item.Tags.Overlaps(_cachedOpenFireTag.Value);
    }
}
