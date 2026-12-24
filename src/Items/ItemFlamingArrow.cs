using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using FlamingArrow.Config;
using FlamingArrow.Domain;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace FlamingArrow.Items;

public class ItemFlamingArrow : ItemArrow
{
    public static Func<FlamingArrowConfig>? ConfigProvider { get; set; }
    public static Action<IWorldAccessor, BlockPos, Vec3d>? ClientIgniteStepParticleHook { get; set; }

    private static readonly HashSet<string> SupportedMaterialSet = new(ArrowConstants.SupportedMaterials, StringComparer.Ordinal);
    private static readonly HashSet<string> SupportedFuelSet = new(ArrowConstants.SupportedFuels, StringComparer.Ordinal);
    // Avoid direct field refs: VS 1.22 uses NatFloat and VS 1.23+ uses INatFloat.
    private static readonly FieldInfo FreshHoursField = typeof(TransitionableProperties).GetField("FreshHours")
        ?? throw new MissingFieldException(nameof(TransitionableProperties), "FreshHours");
    private static readonly FieldInfo TransitionHoursField = typeof(TransitionableProperties).GetField("TransitionHours")
        ?? throw new MissingFieldException(nameof(TransitionableProperties), "TransitionHours");

    private TransitionableProperties[]? _burnProps;

    public string FuelKey { get; private set; } = "straw";
    public string MaterialKey { get; private set; } = "flint";
    public bool IsLitVariant { get; private set; }

    public static FlamingArrowConfig ActiveConfig => ConfigProvider?.Invoke() ?? FlamingArrowConfig.CreateDefault();

    public override void OnLoaded(ICoreAPI api)
    {
        base.OnLoaded(api);
        if (TryParseVariant(Code?.Path ?? string.Empty, out string fuel, out bool isLit, out string material))
        {
            FuelKey = fuel;
            IsLitVariant = isLit;
            MaterialKey = material;
        }
    }

    public static bool TryParseVariant(string codePath, out string fuel, out bool isLit, out string material)
    {
        fuel = string.Empty;
        isLit = false;
        material = string.Empty;

        if (string.IsNullOrEmpty(codePath))
        {
            return false;
        }

        string[] parts = codePath.Split('-');
        if (parts.Length != 4 || parts[0] != "arrow")
        {
            return false;
        }

        if (!SupportedFuelSet.Contains(parts[1]) || !SupportedMaterialSet.Contains(parts[3]))
        {
            return false;
        }

        if (parts[2] == "lit")
        {
            isLit = true;
        }
        else if (parts[2] == "unlit")
        {
            isLit = false;
        }
        else
        {
            return false;
        }

        fuel = parts[1];
        material = parts[3];
        return true;
    }

    public static double ComputeTransitionedHoursFromRemaining(double burnHours, double remainingHours)
    {
        double clampedRemaining = Math.Clamp(remainingHours, 0.0, Math.Max(0.0, burnHours));
        return Math.Max(0.0, burnHours - clampedRemaining);
    }

    public static double GetRemainingBurnHours(IWorldAccessor world, ItemStack? stack, FlamingArrowConfig config)
    {
        if (stack?.Collectible is not ItemFlamingArrow arrow)
        {
            return 0.0;
        }

        double burnHours = config.GetFuel(arrow.FuelKey).BurnHours;
        TransitionState? state = arrow.UpdateAndGetTransitionState(world, new DummySlot(stack), EnumTransitionType.Burn);
        if (state == null)
        {
            return burnHours;
        }

        return Math.Max(0.0, burnHours - state.TransitionedHours);
    }

    public static ItemStack CreateLitStack(
        IWorldAccessor world,
        string fuel,
        string material,
        double? remainingHours,
        FlamingArrowConfig config)
    {
        Item? litItem = world.GetItem(new AssetLocation(ArrowConstants.ItemCode(fuel, "lit", material)));
        var stack = new ItemStack(litItem);
        if (remainingHours.HasValue && litItem is ItemFlamingArrow arrow)
        {
            double burnHours = config.GetFuel(fuel).BurnHours;
            double transitioned = ComputeTransitionedHoursFromRemaining(burnHours, remainingHours.Value);
            arrow.SetTransitionState(stack, EnumTransitionType.Burn, (float)transitioned);
        }

        return stack;
    }

    public static ItemStack CreateUnlitStack(IWorldAccessor world, string fuel, string material, int stackSize = 1)
    {
        Item? unlitItem = world.GetItem(new AssetLocation(ArrowConstants.ItemCode(fuel, "unlit", material)));
        return new ItemStack(unlitItem, Math.Max(1, stackSize));
    }

    public static TransitionableProperties CreateBurnTransitionProperties(double burnHours, JsonItemStack targetStack)
    {
        var props = new TransitionableProperties
        {
            Type = EnumTransitionType.Burn,
            TransitionedStack = targetStack,
            TransitionRatio = 1f
        };
        FreshHoursField.SetValue(props, NatFloat.createUniform(0f, 0f));
        TransitionHoursField.SetValue(props, NatFloat.createUniform((float)burnHours, 0f));
        return props;
    }

    public override TransitionableProperties[] GetTransitionableProperties(IWorldAccessor world, ItemStack itemstack, Entity forEntity)
    {
        if (!IsLitVariant)
        {
            return base.GetTransitionableProperties(world, itemstack, forEntity);
        }

        if (_burnProps == null)
        {
            double burnHours = ActiveConfig.GetFuel(FuelKey).BurnHours;
            var targetStack = new JsonItemStack
            {
                Type = EnumItemClass.Item,
                Code = new AssetLocation(ArrowConstants.VanillaArrowheadCode(MaterialKey))
            };
            targetStack.Resolve(world, "flamingarrow burn transition");

            _burnProps = new[]
            {
                CreateBurnTransitionProperties(burnHours, targetStack)
            };
        }

        return _burnProps;
    }

    public override byte[] GetLightHsv(IBlockAccessor blockAccessor, BlockPos pos, ItemStack? stack = null)
    {
        if (!IsLitVariant)
        {
            return base.GetLightHsv(blockAccessor, pos, stack);
        }

        return ActiveConfig.GetFuel(FuelKey).HeldLightHsv;
    }

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling)
    {
        if (!IsLitVariant && blockSel != null)
        {
            IWorldAccessor world = byEntity.World;
            BlockPos blockPos = blockSel.Position;
            IIgnitable? ignitable = world.BlockAccessor.GetBlock(blockPos).GetInterface<IIgnitable>(world, blockPos);
            if (ignitable != null && HasUseClaim(world, byEntity, blockPos))
            {
                if (ignitable.OnTryIgniteStack(byEntity, blockPos, slot, 0f) != EnumIgniteState.NotIgnitable)
                {
                    handling = EnumHandHandling.PreventDefault;
                    return;
                }
            }
        }

        base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling);
    }

    public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel)
    {
        if (IsLitVariant || blockSel == null)
        {
            return base.OnHeldInteractStep(secondsUsed, slot, byEntity, blockSel, entitySel);
        }

        IWorldAccessor world = byEntity.World;
        BlockPos blockPos = blockSel.Position;
        IIgnitable? ignitable = world.BlockAccessor.GetBlock(blockPos).GetInterface<IIgnitable>(world, blockPos);
        if (ignitable == null || !HasUseClaim(world, byEntity, blockPos))
        {
            return base.OnHeldInteractStep(secondsUsed, slot, byEntity, blockSel, entitySel);
        }

        switch (ignitable.OnTryIgniteStack(byEntity, blockPos, slot, secondsUsed))
        {
            case EnumIgniteState.Ignitable:
                if (world.Side == EnumAppSide.Client && secondsUsed > 0.25f && (int)(30f * secondsUsed) % 2 == 1)
                {
                    ClientIgniteStepParticleHook?.Invoke(world, blockPos, blockSel.HitPosition);
                }
                return true;

            case EnumIgniteState.IgniteNow:
                if (world.Side == EnumAppSide.Client)
                {
                    return false;
                }

                world.PlaySoundAt(new AssetLocation("sounds/torch-ignite"), byEntity, null, randomizePitch: false, 16f);
                ItemStack litStack = CreateLitStack(world, FuelKey, MaterialKey, null, ActiveConfig);
                if (slot.StackSize == 1)
                {
                    slot.Itemstack = litStack;
                }
                else
                {
                    slot.TakeOut(1);
                    if (!byEntity.TryGiveItemStack(litStack))
                    {
                        world.SpawnItemEntity(litStack, byEntity.Pos.XYZ);
                    }
                }
                slot.MarkDirty();
                return false;

            default:
                return base.OnHeldInteractStep(secondsUsed, slot, byEntity, blockSel, entitySel);
        }
    }

    public override void OnHeldIdle(ItemSlot slot, EntityAgent byEntity)
    {
        if (!IsLitVariant || api.World.Side != EnumAppSide.Server || slot.Itemstack == null)
        {
            return;
        }

        if (ShouldExtinguishEntity(api.World, byEntity))
        {
            api.World.PlaySoundAt(new AssetLocation("sounds/effect/extinguish"), byEntity.Pos.X, byEntity.Pos.InternalY + 0.75, byEntity.Pos.Z, null, randomizePitch: false, 16f);
            int stackSize = slot.Itemstack.StackSize;
            slot.Itemstack = CreateUnlitStack(api.World, FuelKey, MaterialKey, stackSize);
            slot.MarkDirty();
            return;
        }

        UpdateAndGetTransitionStates(api.World, slot);
    }

    public override void OnGroundIdle(EntityItem entityItem)
    {
        if (!IsLitVariant || api.World.Side != EnumAppSide.Server || entityItem.Itemstack == null)
        {
            return;
        }

        if (ShouldExtinguishEntity(api.World, entityItem))
        {
            api.World.PlaySoundAt(new AssetLocation("sounds/effect/extinguish"), entityItem, null, randomizePitch: false, 16f);
            int stackSize = entityItem.Itemstack.StackSize;
            entityItem.Itemstack = CreateUnlitStack(api.World, FuelKey, MaterialKey, stackSize);
            entityItem.WatchedAttributes.MarkPathDirty("itemstack");
            return;
        }

        var dummy = new DummySlot(entityItem.Itemstack);
        UpdateAndGetTransitionStates(api.World, dummy);
        if (dummy.Itemstack != entityItem.Itemstack)
        {
            entityItem.Itemstack = dummy.Itemstack;
            entityItem.WatchedAttributes.MarkPathDirty("itemstack");
        }
    }

    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
    {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
        FuelConfig fuelCfg = ActiveConfig.GetFuel(FuelKey);

        if (IsLitVariant)
        {
            double remaining = GetRemainingBurnHours(world, inSlot.Itemstack, ActiveConfig);
            dsc.AppendLine(Lang.Get("flamingarrow:tooltip-burn-remaining", remaining));
        }
        else
        {
            dsc.AppendLine(Lang.Get("flamingarrow:tooltip-ignite-hint"));
        }

        if (fuelCfg.DotDurationSeconds > 0 && fuelCfg.DotDamagePerSecond > 0)
        {
            dsc.AppendLine(Lang.Get("flamingarrow:tooltip-fire-dot", fuelCfg.DotDamagePerSecond, fuelCfg.DotDurationSeconds));
        }
    }

    public static bool ShouldExtinguishEntity(IWorldAccessor world, Entity entity)
    {
        BlockPos pos = entity.Pos.AsBlockPos;
        bool inWater = entity.Swimming || IsInNonLavaLiquid(world.BlockAccessor, pos);
        int rainHeight = world.BlockAccessor.GetRainMapHeightAt(pos.X, pos.Z);
        bool skyExposed = entity.Pos.Y >= rainHeight;
        float precipitation = skyExposed ? GetRainPrecipitation(world, entity.Pos.XYZ) : 0f;

        return BurnMath.ShouldExtinguish(inWater, skyExposed, precipitation, ActiveConfig.RainExtinguishThreshold);
    }

    public static bool IsInNonLavaLiquid(IBlockAccessor blockAccessor, BlockPos pos)
    {
        Block block = blockAccessor.GetBlock(pos, BlockLayersAccess.Fluid);
        return block.IsLiquid() && block.LiquidCode != "lava";
    }

    private static float GetRainPrecipitation(IWorldAccessor world, Vec3d pos)
    {
        WeatherSystemBase? weather = world.Api.ModLoader.GetModSystem<WeatherSystemBase>();
        if (weather == null)
        {
            return 0f;
        }

        return weather.GetPrecipitation(pos);
    }

    private static bool HasUseClaim(IWorldAccessor world, EntityAgent byEntity, BlockPos pos)
    {
        if (byEntity is EntityPlayer entityPlayer)
        {
            return world.Claims.TryAccess(entityPlayer.Player, pos, EnumBlockAccessFlags.Use);
        }

        return true;
    }
}
