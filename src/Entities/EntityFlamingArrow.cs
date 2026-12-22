using System;
using FlamingArrow.Config;
using FlamingArrow.Domain;
using FlamingArrow.Items;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace FlamingArrow.Entities;

public enum BlockIgnitionAction
{
    None,
    IgniteIgnitable,
    PlaceFire
}

public class EntityFlamingArrow : EntityProjectile, IProjectile
{
    public static System.Func<FlamingArrowConfig>? ConfigProvider { get; set; }
    public static System.Func<Entity, bool>? AutoLightVerifierHook { get; set; }
    public static System.Action<Entity, string, long?>? RegisterBurnHook { get; set; }
    public static System.Action<EntityFlamingArrow>? ClientParticleHook { get; set; }

    private const double ExtinguishedDespawnSeconds = 600.0;
    private double _extinguishedAgeSeconds;
    private bool _blockIgnitionChecked;

    public bool IsLit
    {
        get => WatchedAttributes.GetBool("isLit", false);
        private set => WatchedAttributes.SetBool("isLit", value);
    }

    public string FuelKey
    {
        get
        {
            string saved = WatchedAttributes.GetString("fuel", string.Empty);
            if (!string.IsNullOrEmpty(saved))
            {
                return saved;
            }
            return ParseEntityVariant(Code?.Path ?? string.Empty).fuel;
        }
    }

    public string MaterialKey
    {
        get
        {
            string saved = WatchedAttributes.GetString("material", string.Empty);
            if (!string.IsNullOrEmpty(saved))
            {
                return saved;
            }
            return ParseEntityVariant(Code?.Path ?? string.Empty).material;
        }
    }

    public double BurnEndTotalHours
    {
        get => WatchedAttributes.GetDouble("burnEndTotalHours", 0.0);
        private set => WatchedAttributes.SetDouble("burnEndTotalHours", value);
    }

    private static FlamingArrowConfig ActiveConfig => ConfigProvider?.Invoke() ?? FlamingArrowConfig.CreateDefault();

    public static bool ShouldTransitionToCharred(bool isLit, double nowTotalHours, double burnEndTotalHours)
    {
        return isLit && BurnMath.IsBurnExpired(nowTotalHours, burnEndTotalHours);
    }

    public static bool TryRegisterImpactDot(
        bool shouldBurn,
        long targetEntityId,
        double durationSeconds,
        float totalDps,
        long? causeEntityId,
        FireDotTracker tracker)
    {
        if (!shouldBurn)
        {
            return false;
        }

        tracker.ApplyOrRefresh(targetEntityId, durationSeconds, totalDps, causeEntityId);
        return true;
    }

    public static BlockIgnitionAction SelectBlockIgnitionAction(
        bool allowIgnitableLighting,
        bool isIgnitableBlock,
        bool hasUseClaim,
        bool allowBlockIgnition,
        bool isCombustible,
        bool allowFireSpread,
        bool hasBuildClaim)
    {
        if (isIgnitableBlock)
        {
            return allowIgnitableLighting && hasUseClaim
                ? BlockIgnitionAction.IgniteIgnitable
                : BlockIgnitionAction.None;
        }

        if (allowBlockIgnition && isCombustible && allowFireSpread && hasBuildClaim)
        {
            return BlockIgnitionAction.PlaceFire;
        }

        return BlockIgnitionAction.None;
    }

    void IProjectile.PreInitialize()
    {
        Collectible = true;
        SetInitialRotation();

        if (World.Side != EnumAppSide.Server)
        {
            return;
        }

        var (fuel, material) = ParseEntityVariant(Code?.Path ?? string.Empty);
        WatchedAttributes.SetString("fuel", fuel);
        WatchedAttributes.SetString("material", material);

        bool stackIsLit = ProjectileStack?.Collectible is ItemFlamingArrow arrow && arrow.IsLitVariant;
        bool bowAutoLit = !stackIsLit
            && WeaponStack?.Attributes?.GetBool("flamingarrowAutoLit") == true
            && FiredBy != null
            && (AutoLightVerifierHook?.Invoke(FiredBy) ?? false);

        if (WeaponStack?.Attributes != null)
        {
            WeaponStack.Attributes.RemoveAttribute("flamingarrowAutoLit");
        }

        if (stackIsLit || bowAutoLit)
        {
            FlamingArrowConfig cfg = ActiveConfig;
            double remainingHours = stackIsLit
                ? ItemFlamingArrow.GetRemainingBurnHours(World, ProjectileStack, cfg)
                : cfg.GetFuel(fuel).BurnHours;

            IsLit = true;
            BurnEndTotalHours = BurnMath.ComputeEndTotalHours(World.Calendar.TotalHours, remainingHours);
            if (!stackIsLit)
            {
                ProjectileStack = ItemFlamingArrow.CreateLitStack(World, fuel, material, remainingHours, cfg);
            }
            SyncLightHsv();
        }
        else
        {
            IsLit = false;
            BurnEndTotalHours = 0.0;
            LightHsv = null!;
        }
    }

    public override void Initialize(EntityProperties properties, ICoreAPI api, long InChunkIndex3d)
    {
        base.Initialize(properties, api, InChunkIndex3d);
        SyncLightHsv();

        if (api.Side == EnumAppSide.Client)
        {
            WatchedAttributes.RegisterModifiedListener("isLit", SyncLightHsv);
        }
        else
        {
            if (FiredBy == null)
            {
                long firedById = WatchedAttributes.GetLong("firedBy", 0L);
                if (firedById != 0L)
                {
                    FiredBy = api.World.GetEntityById(firedById);
                }
            }

            if (ShouldTransitionToCharred(IsLit, World.Calendar.TotalHours, BurnEndTotalHours))
            {
                TransitionToCharredStub();
            }
        }
    }

    public override void OnGameTick(float dt)
    {
        if (Api.Side == EnumAppSide.Server && Stuck && !Collided && collisionTestBox != null
            && !collTester.IsColliding(World.BlockAccessor, collisionTestBox, Pos.XYZ))
        {
            WatchedAttributes.SetBool("stuck", false);
            Stuck = false;
            beforeCollided = false;
        }

        base.OnGameTick(dt);

        if (!Alive || ShouldDespawn)
        {
            return;
        }

        if (Api.Side == EnumAppSide.Server)
        {
            if (IsLit)
            {
                if (ItemFlamingArrow.ShouldExtinguishEntity(World, this))
                {
                    ExtinguishToUnlit();
                    return;
                }

                if (Stuck && ShouldTransitionToCharred(IsLit, World.Calendar.TotalHours, BurnEndTotalHours))
                {
                    TransitionToCharredStub();
                    return;
                }
            }
            else
            {
                _extinguishedAgeSeconds += dt;
                if (_extinguishedAgeSeconds >= ExtinguishedDespawnSeconds)
                {
                    Die();
                }
            }
        }
        else if (IsLit)
        {
            ClientParticleHook?.Invoke(this);
        }
    }

    protected override void IsColliding(EntityPos pos, double impactSpeed)
    {
        bool wasBeforeCollided = beforeCollided;
        base.IsColliding(pos, impactSpeed);

        if (Api.Side == EnumAppSide.Server && IsLit && !_blockIgnitionChecked && !wasBeforeCollided && beforeCollided)
        {
            _blockIgnitionChecked = true;
            TryIgniteStruckBlock();
        }
    }

    protected override void ImpactOnEntity(Entity target)
    {
        bool shouldBurn = Alive && Api.Side == EnumAppSide.Server && IsLit && CanDealDamage(target);
        string fuel = FuelKey;
        long? causeId = FiredBy?.EntityId;

        base.ImpactOnEntity(target);

        if (shouldBurn)
        {
            RegisterBurnHook?.Invoke(target, fuel, causeId);
        }
    }

    public override ItemStack? OnCollected(Entity byEntity)
    {
        if (IsLit)
        {
            FlamingArrowConfig cfg = ActiveConfig;
            double remaining = BurnMath.ComputeRemainingHours(World.Calendar.TotalHours, BurnEndTotalHours);
            return ItemFlamingArrow.CreateLitStack(World, FuelKey, MaterialKey, remaining, cfg);
        }

        return ItemFlamingArrow.CreateUnlitStack(World, FuelKey, MaterialKey, 1);
    }

    private void SyncLightHsv()
    {
        LightHsv = IsLit ? ActiveConfig.GetFuel(FuelKey).LightHsv : null!;
    }

    private void ExtinguishToUnlit()
    {
        IsLit = false;
        BurnEndTotalHours = 0.0;
        LightHsv = null!;
        _extinguishedAgeSeconds = 0.0;
        ProjectileStack = ItemFlamingArrow.CreateUnlitStack(World, FuelKey, MaterialKey, 1);
        World.PlaySoundAt(new AssetLocation("sounds/effect/extinguish"), this, null, randomizePitch: false, 16f);
        WatchedAttributes.MarkAllDirty();
    }

    private void TransitionToCharredStub()
    {
        string material = MaterialKey;
        EntityProperties? charredType = World.GetEntityType(new AssetLocation(ArrowConstants.CharredEntityCode(material)));
        if (charredType != null)
        {
            Entity charred = World.ClassRegistry.CreateEntity(charredType);
            charred.Pos.SetFrom(Pos);
            charred.Pos.Motion.Set(0.0, 0.0, 0.0);
            charred.World = World;
            if (charred is EntityCharredArrow charredArrow)
            {
                charredArrow.Stuck = true;
                charredArrow.WatchedAttributes.SetBool("stuck", true);
                charredArrow.WatchedAttributes.SetString("material", material);
                charredArrow.Collectible = true;
                Item? arrowhead = World.GetItem(new AssetLocation(ArrowConstants.VanillaArrowheadCode(material)));
                if (arrowhead != null)
                {
                    charredArrow.ProjectileStack = new ItemStack(arrowhead);
                }
            }
            World.SpawnEntity(charred);
        }

        Die();
    }

    private void TryIgniteStruckBlock()
    {
        FlamingArrowConfig cfg = ActiveConfig;
        IBlockAccessor ba = World.BlockAccessor;
        BlockPos? hitPos = FindStruckBlockPos(ba);
        if (hitPos == null)
        {
            return;
        }

        Block hitBlock = ba.GetBlock(hitPos);
        IIgnitable? ignitable = hitBlock.GetInterface<IIgnitable>(World, hitPos);
        IPlayer? shooter = (FiredBy as EntityPlayer)?.Player;

        bool hasUseClaim = shooter != null && World.Claims.TryAccess(shooter, hitPos, EnumBlockAccessFlags.Use);
        bool allowFireSpread = World.Config.GetBool("allowFireSpread", true);
        bool isCombustible = hitBlock.CombustibleProps != null && hitBlock.CombustibleProps.BurnDuration > 0f;

        Vec3d dir = motionBeforeCollide.LengthSq() > 0.0001 ? motionBeforeCollide.Clone().Normalize() : new Vec3d(0, -1, 0);
        BlockPos airPos = Pos.AsBlockPos;
        if (airPos.Equals(hitPos))
        {
            airPos = hitPos.AddCopy(BlockFacing.FromVector(dir.X, dir.Y, dir.Z)?.Opposite ?? BlockFacing.UP);
        }

        bool hasBuildClaim = shooter != null
            && World.Claims.TryAccess(shooter, hitPos, EnumBlockAccessFlags.BuildOrBreak)
            && World.Claims.TryAccess(shooter, airPos, EnumBlockAccessFlags.BuildOrBreak);

        BlockIgnitionAction action = SelectBlockIgnitionAction(
            cfg.AllowIgnitableBlockLighting,
            ignitable != null,
            hasUseClaim,
            cfg.AllowBlockIgnition,
            isCombustible,
            allowFireSpread,
            hasBuildClaim);

        if (action == BlockIgnitionAction.IgniteIgnitable && ignitable != null)
        {
            EntityAgent? agent = FiredBy as EntityAgent;
            EnumIgniteState state = ignitable.OnTryIgniteBlock(agent, hitPos, 5f);
            if (state == EnumIgniteState.Ignitable || state == EnumIgniteState.IgniteNow)
            {
                EnumHandling handling = EnumHandling.PassThrough;
                ignitable.OnTryIgniteBlockOver(agent, hitPos, 5f, ref handling);
            }
        }
        else if (action == BlockIgnitionAction.PlaceFire && ba.GetBlock(airPos).BlockId == 0)
        {
            Block? fireBlock = World.GetBlock(new AssetLocation("game:fire"));
            if (fireBlock != null)
            {
                ba.SetBlock(fireBlock.BlockId, airPos);
                BlockFacing fireFace = BlockFacing.FromVector(airPos.X - hitPos.X, airPos.Y - hitPos.Y, airPos.Z - hitPos.Z) ?? BlockFacing.UP;
                ba.GetBlockEntity(airPos)?.GetBehavior<BEBehaviorBurning>()?.OnFirePlaced(fireFace, shooter?.PlayerUID);
            }
        }
    }

    private BlockPos? FindStruckBlockPos(IBlockAccessor ba)
    {
        BlockPos basePos = Pos.AsBlockPos;
        if (ba.GetBlock(basePos).BlockId != 0 && !ba.GetBlock(basePos).IsLiquid())
        {
            return basePos;
        }

        Vec3d dir = motionBeforeCollide.LengthSq() > 0.0001
            ? motionBeforeCollide.Clone().Normalize()
            : Pos.Motion.Clone().Normalize();

        BlockPos ahead = Pos.XYZ.AddCopy(dir.X * 0.25, dir.Y * 0.25, dir.Z * 0.25).AsBlockPos;
        if (ba.GetBlock(ahead).BlockId != 0 && !ba.GetBlock(ahead).IsLiquid())
        {
            return ahead;
        }

        return null;
    }

    private static (string fuel, string material) ParseEntityVariant(string codePath)
    {
        string[] parts = codePath.Split('-');
        if (parts.Length == 3 && parts[0] == "flamingarrow")
        {
            return (parts[1], parts[2]);
        }

        return ("straw", "flint");
    }
}
