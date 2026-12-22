using System.Reflection;
using FlamingArrow.Config;
using FlamingArrow.Entities;
using FlamingArrow.Items;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace FlamingArrow.Systems;

public sealed class FlamingArrowModSystem : ModSystem
{
    private const string ConfigFileName = "flamingarrow.json";

    private Harmony? _harmony;
    private FireDotSystem? _fireDotSystem;
    private long _dotTickListenerId;

    public FlamingArrowConfig Config { get; private set; } = FlamingArrowConfig.CreateDefault();

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        LoadConfig(api);

        ItemFlamingArrow.ConfigProvider = () => Config;
        EntityFlamingArrow.ConfigProvider = () => Config;
        BowDrawIgnitionPatch.ConfigProvider = () => Config;
        EntityFlamingArrow.AutoLightVerifierHook = entity =>
            entity is EntityAgent agent && IgnitionSourceDetector.HasIgnitionSource(agent, Config.AutoLightRadius);

        api.RegisterItemClass("ItemFlamingArrow", typeof(ItemFlamingArrow));
        api.RegisterEntity("EntityFlamingArrow", typeof(EntityFlamingArrow));
        api.RegisterEntity("EntityCharredArrow", typeof(EntityCharredArrow));

        if (!Harmony.HasAnyPatches(Mod.Info.ModID))
        {
            _harmony = new Harmony(Mod.Info.ModID);
            MethodInfo? target = AccessTools.Method(typeof(ItemBow), nameof(ItemBow.OnHeldInteractStep));
            MethodInfo? postfix = AccessTools.Method(typeof(BowDrawIgnitionPatch), nameof(BowDrawIgnitionPatch.Postfix));
            if (target != null && postfix != null)
            {
                _harmony.Patch(target, postfix: new HarmonyMethod(postfix));
            }
        }
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);
        _fireDotSystem = new FireDotSystem(api, Config);
        EntityFlamingArrow.RegisterBurnHook = _fireDotSystem.RegisterBurn;
        _dotTickListenerId = api.Event.RegisterGameTickListener(_fireDotSystem.OnServerTick, 500);
    }

    public override void Dispose()
    {
        if (_dotTickListenerId != 0 && Mod != null)
        {
            // Listener is cleaned up by server event bus on shutdown; reset ID
            _dotTickListenerId = 0;
        }

        ItemFlamingArrow.ConfigProvider = null;
        EntityFlamingArrow.ConfigProvider = null;
        BowDrawIgnitionPatch.ConfigProvider = null;
        EntityFlamingArrow.AutoLightVerifierHook = null;
        EntityFlamingArrow.RegisterBurnHook = null;
        IgnitionSourceDetector.ResetTagCache();

        _harmony?.UnpatchAll(Mod.Info.ModID);
        _harmony = null;
        _fireDotSystem = null;
        base.Dispose();
    }

    private void LoadConfig(ICoreAPI api)
    {
        FlamingArrowConfig? loaded = api.LoadModConfig<FlamingArrowConfig>(ConfigFileName);
        if (loaded == null)
        {
            loaded = FlamingArrowConfig.CreateDefault();
            api.StoreModConfig(loaded, ConfigFileName);
        }

        loaded.ValidateAndClamp(out var warnings);
        foreach (string warning in warnings)
        {
            api.Logger.Warning("[flamingarrow] {0}", warning);
        }

        Config = loaded;
    }
}
