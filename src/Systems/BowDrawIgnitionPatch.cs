using System.Reflection;
using FlamingArrow.Config;
using FlamingArrow.Items;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace FlamingArrow.Systems;

public static class BowDrawIgnitionPatch
{
    public static System.Func<FlamingArrowConfig>? ConfigProvider { get; set; }
    public static System.Action<EntityAgent>? ClientDrawIgnitionHook { get; set; }

    private static readonly MethodInfo? GetNextArrowMethod = AccessTools.Method(typeof(ItemBow), "GetNextArrow");

    public static void Postfix(ItemBow __instance, float secondsUsed, ItemSlot slot, EntityAgent byEntity)
    {
        if (slot?.Itemstack == null || byEntity == null)
        {
            return;
        }

        float prevSec = slot.Itemstack.TempAttributes.GetFloat("flamingarrowLastDrawSec", float.MaxValue);
        if (secondsUsed <= 0.08f || secondsUsed < prevSec)
        {
            slot.Itemstack.Attributes.RemoveAttribute("flamingarrowAutoLit");
            slot.Itemstack.TempAttributes.RemoveAttribute("flamingarrowIgniteCued");
        }
        slot.Itemstack.TempAttributes.SetFloat("flamingarrowLastDrawSec", secondsUsed);

        FlamingArrowConfig cfg = ConfigProvider?.Invoke() ?? FlamingArrowConfig.CreateDefault();
        if (!cfg.EnableBowDrawAutoLight)
        {
            return;
        }

        ItemSlot? nextArrow = GetNextArrowMethod?.Invoke(__instance, new object[] { byEntity }) as ItemSlot;
        if (nextArrow?.Itemstack?.Collectible is not ItemFlamingArrow arrow || arrow.IsLitVariant)
        {
            return;
        }

        if (!IgnitionSourceDetector.HasIgnitionSource(byEntity, cfg.AutoLightRadius, nextArrow.Itemstack))
        {
            return;
        }

        if (byEntity.World.Side == EnumAppSide.Server)
        {
            slot.Itemstack.Attributes.SetBool("flamingarrowAutoLit", true);
        }
        else
        {
            ClientDrawIgnitionHook?.Invoke(byEntity);
        }

        if (!slot.Itemstack.TempAttributes.GetBool("flamingarrowIgniteCued"))
        {
            slot.Itemstack.TempAttributes.SetBool("flamingarrowIgniteCued", true);
            if (byEntity.World.Side == EnumAppSide.Server)
            {
                byEntity.World.PlaySoundAt(new AssetLocation("sounds/torch-ignite"), byEntity, null, randomizePitch: false, 12f);
            }
        }
    }
}
