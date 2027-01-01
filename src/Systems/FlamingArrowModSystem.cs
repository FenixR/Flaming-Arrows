using System;
using System.Reflection;
using System.Text;
using FlamingArrow.Config;
using FlamingArrow.Domain;
using FlamingArrow.Entities;
using FlamingArrow.Items;
using HarmonyLib;
using Newtonsoft.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace FlamingArrow.Systems;

public sealed class FlamingArrowModSystem : ModSystem
{
    private const string ConfigFileName = "flamingarrow.json";
    private const string SyncedConfigWorldKey = "flamingarrow.config";

    private ICoreAPI? _api;
    private ICoreServerAPI? _sapi;
    private Harmony? _harmony;
    private FireDotSystem? _fireDotSystem;
    private long _dotTickListenerId;
    private string? _lastSyncedConfigJson;

    public FlamingArrowConfig Config { get; private set; } = FlamingArrowConfig.CreateDefault();

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        _api = api;
        LoadConfig(api);

        ItemFlamingArrow.ConfigProvider = GetEffectiveConfig;
        EntityFlamingArrow.ConfigProvider = GetEffectiveConfig;
        BowDrawIgnitionPatch.ConfigProvider = GetEffectiveConfig;
        EntityFlamingArrow.AutoLightVerifierHook = entity =>
            entity is EntityAgent agent && IgnitionSourceDetector.HasIgnitionSource(agent, GetEffectiveConfig().AutoLightRadius);

        api.RegisterItemClass("ItemFlamingArrow", typeof(ItemFlamingArrow));
        api.RegisterEntity("EntityFlamingArrow", typeof(EntityFlamingArrow));
        api.RegisterEntity("EntityCharredArrow", typeof(EntityCharredArrow));
        api.RegisterEntityBehaviorClass(EntityBehaviorEmbeddedArrowheads.BehaviorCode, typeof(EntityBehaviorEmbeddedArrowheads));

        string modId = Mod?.Info?.ModID ?? ArrowConstants.ModId;
        if (!Harmony.HasAnyPatches(modId))
        {
            _harmony = new Harmony(modId);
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
        _sapi = api;
        api.World.Config.SetString(SyncedConfigWorldKey, EncodeSyncedConfig(Config));

        _fireDotSystem = new FireDotSystem(api, Config);
        EntityFlamingArrow.RegisterBurnHook = _fireDotSystem.RegisterBurn;
        _dotTickListenerId = api.Event.RegisterGameTickListener(_fireDotSystem.OnServerTick, 500);

        api.Event.OnEntityLoaded += OnServerEntityLoaded;
        api.Event.OnEntityDeath += OnServerEntityDeath;
    }

    public override void Dispose()
    {
        if (_sapi != null)
        {
            if (_dotTickListenerId != 0)
            {
                _sapi.Event.UnregisterGameTickListener(_dotTickListenerId);
                _dotTickListenerId = 0;
            }
            _sapi.Event.OnEntityLoaded -= OnServerEntityLoaded;
            _sapi.Event.OnEntityDeath -= OnServerEntityDeath;
            _sapi = null;
        }

        _api = null;
        ItemFlamingArrow.ConfigProvider = null;
        EntityFlamingArrow.ConfigProvider = null;
        BowDrawIgnitionPatch.ConfigProvider = null;
        EntityFlamingArrow.AutoLightVerifierHook = null;
        EntityFlamingArrow.RegisterBurnHook = null;
        IgnitionSourceDetector.ResetTagCache();

        string modId = Mod?.Info?.ModID ?? ArrowConstants.ModId;
        _harmony?.UnpatchAll(modId);
        _harmony = null;
        _fireDotSystem = null;
        base.Dispose();
    }

    private FlamingArrowConfig GetEffectiveConfig()
    {
        if (_api?.Side == EnumAppSide.Client && _api.World?.Config != null)
        {
            string? synced = _api.World.Config.GetString(SyncedConfigWorldKey);
            if (!string.IsNullOrEmpty(synced) && !string.Equals(synced, _lastSyncedConfigJson, System.StringComparison.Ordinal))
            {
                FlamingArrowConfig? parsed = DecodeSyncedConfig(synced);
                if (parsed != null)
                {
                    parsed.ValidateAndClamp(out _);
                    Config = parsed;
                    _lastSyncedConfigJson = synced;
                }
            }
        }

        return Config;
    }

    private void OnServerEntityLoaded(Entity entity)
    {
        if (entity?.WatchedAttributes[EntityBehaviorEmbeddedArrowheads.AttributeKey] is StringArrayAttribute arr
            && arr.value != null && arr.value.Length > 0
            && entity.GetBehavior<EntityBehaviorEmbeddedArrowheads>() == null)
        {
            entity.AddBehavior(new EntityBehaviorEmbeddedArrowheads(entity));
        }
    }

    private void OnServerEntityDeath(Entity entity, DamageSource damageSource)
    {
        if (_sapi == null || entity == null || entity.GetBehavior<EntityBehaviorHarvestable>() != null)
        {
            return;
        }

        ItemStack[] drops = EntityBehaviorEmbeddedArrowheads.PopArrowheadStacks(entity, _sapi.World);
        foreach (ItemStack stack in drops)
        {
            _sapi.World.SpawnItemEntity(stack, entity.Pos.XYZ.AddCopy(0.0, 0.25, 0.0));
        }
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

    // StringAttribute.ToJsonToken() in VS 1.22/1.23 does not escape double quotes, so raw JSON
    // in World.Config breaks WorldConfig.loadFromSavegame() when editing a singleplayer save.
    public static string EncodeSyncedConfig(FlamingArrowConfig config) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(config)));

    public static FlamingArrowConfig? DecodeSyncedConfig(string synced)
    {
        if (string.IsNullOrWhiteSpace(synced))
        {
            return null;
        }

        try
        {
            string trimmed = synced.TrimStart();
            string json = trimmed.StartsWith('{')
                ? trimmed
                : Encoding.UTF8.GetString(Convert.FromBase64String(trimmed));

            return JsonConvert.DeserializeObject<FlamingArrowConfig>(json);
        }
        catch (FormatException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
