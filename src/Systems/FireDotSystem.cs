using FlamingArrow.Config;
using FlamingArrow.Domain;
using FlamingArrow.Items;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace FlamingArrow.Systems;

public sealed class FireDotSystem
{
    private readonly ICoreServerAPI _sapi;
    private readonly FlamingArrowConfig _config;
    private readonly FireDotTracker _tracker = new();

    public FireDotSystem(ICoreServerAPI sapi, FlamingArrowConfig config)
    {
        _sapi = sapi;
        _config = config;
    }

    public int ActiveCount => _tracker.ActiveCount;

    public void RegisterBurn(Entity target, string fuel, long? causeEntityId)
    {
        if (target == null || !target.Alive)
        {
            return;
        }

        FuelConfig fuelCfg = _config.GetFuel(fuel);
        if (fuelCfg.DotDurationSeconds <= 0.0 || fuelCfg.DotDamagePerSecond <= 0f)
        {
            return;
        }

        if (target.Swimming || ItemFlamingArrow.IsInNonLavaLiquid(_sapi.World.BlockAccessor, target.Pos.AsBlockPos))
        {
            return;
        }

        _tracker.ApplyOrRefresh(target.EntityId, fuelCfg.DotDurationSeconds, fuelCfg.DotDamagePerSecond, causeEntityId);

        if (fuelCfg.DotDamagePerSecond >= 0.5f)
        {
            target.IsOnFire = true;
            target.OnFireBeginTotalMs = target.World.ElapsedMilliseconds;
            target.WatchedAttributes.RemoveAttribute("flamingarrowSubFire");
        }
        else
        {
            target.WatchedAttributes.SetBool("flamingarrowSubFire", true);
        }
    }

    public void OnServerTick(float dt)
    {
        _tracker.Tick(
            dt,
            ProbeEntityState,
            ApplyTick);
    }

    private (bool alive, bool inWater) ProbeEntityState(long entityId)
    {
        Entity? entity = _sapi.World.GetEntityById(entityId);
        if (entity == null || !entity.Alive)
        {
            return (false, false);
        }

        bool inWater = entity.Swimming || ItemFlamingArrow.IsInNonLavaLiquid(_sapi.World.BlockAccessor, entity.Pos.AsBlockPos);
        return (true, inWater);
    }

    private void ApplyTick(long entityId, float bonusDamage, bool useVanillaFire, bool clearVanillaFire, long? causeEntityId)
    {
        Entity? entity = _sapi.World.GetEntityById(entityId);
        if (entity == null)
        {
            return;
        }

        if (clearVanillaFire)
        {
            if (entity.IsOnFire)
            {
                entity.IsOnFire = false;
            }
            if (entity.WatchedAttributes.GetBool("flamingarrowSubFire"))
            {
                entity.WatchedAttributes.RemoveAttribute("flamingarrowSubFire");
            }
            return;
        }

        if (!entity.Alive)
        {
            return;
        }

        if (useVanillaFire)
        {
            if (!entity.IsOnFire)
            {
                entity.IsOnFire = true;
            }
            if (entity.WatchedAttributes.GetBool("flamingarrowSubFire"))
            {
                entity.WatchedAttributes.RemoveAttribute("flamingarrowSubFire");
            }
            entity.OnFireBeginTotalMs = entity.World.ElapsedMilliseconds;
        }
        else if (bonusDamage > 0f && !entity.WatchedAttributes.GetBool("flamingarrowSubFire"))
        {
            entity.WatchedAttributes.SetBool("flamingarrowSubFire", true);
        }

        if (bonusDamage > 0f)
        {
            Entity? cause = causeEntityId.HasValue ? _sapi.World.GetEntityById(causeEntityId.Value) : null;
            bool hadInvuln = entity.ActivityTimers.TryGetValue("invulnerable", out long prevInvulnMs);

            entity.ReceiveDamage(new DamageSource
            {
                Source = EnumDamageSource.Internal,
                Type = EnumDamageType.Fire,
                SourceEntity = cause,
                CauseEntity = cause,
                IgnoreInvFrames = true
            }, bonusDamage);

            // Prevent 500ms bonus fire DoT ticks from locking mobs into permanent invulnerability frames
            if (!hadInvuln)
            {
                entity.ActivityTimers.Remove("invulnerable");
            }
            else if (entity.ActivityTimers.ContainsKey("invulnerable"))
            {
                entity.ActivityTimers["invulnerable"] = prevInvulnMs;
            }
        }
    }
}
