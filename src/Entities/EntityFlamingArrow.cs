using System;
using System.Collections.Generic;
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
    private bool _hasLastPos;
    private double _lastX;
    private double _lastY;
    private double _lastZ;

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

    private long AttachedEntityId => WatchedAttributes.GetLong("attachedEntityId", 0L);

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

    public static (double wx, double wy, double wz) ComputeAttachedWorldPosition(
        double hostX,
        double hostY,
        double hostZ,
        float hostYaw,
        double localX,
        double localY,
        double localZ)
    {
        double cos = Math.Cos(hostYaw);
        double sin = Math.Sin(hostYaw);
        double wx = hostX + localX * cos + localZ * sin;
        double wy = hostY + localY;
        double wz = hostZ - localX * sin + localZ * cos;
        return (wx, wy, wz);
    }

    public static bool IsFirePlaceableBlock(int blockId, int replaceable)
    {
        return blockId == 0 || replaceable >= 6000;
    }

    public static bool PathIntersectsNonLavaLiquid(
        double startX,
        double startY,
        double startZ,
        double endX,
        double endY,
        double endZ,
        System.Func<int, int, int, bool> isLiquidAt)
    {
        int x = (int)Math.Floor(startX);
        int y = (int)Math.Floor(startY);
        int z = (int)Math.Floor(startZ);

        if (isLiquidAt(x, y, z))
        {
            return true;
        }

        int endXInt = (int)Math.Floor(endX);
        int endYInt = (int)Math.Floor(endY);
        int endZInt = (int)Math.Floor(endZ);

        if (x == endXInt && y == endYInt && z == endZInt)
        {
            return false;
        }

        double dx = endX - startX;
        double dy = endY - startY;
        double dz = endZ - startZ;

        int stepX = dx > 0 ? 1 : (dx < 0 ? -1 : 0);
        int stepY = dy > 0 ? 1 : (dy < 0 ? -1 : 0);
        int stepZ = dz > 0 ? 1 : (dz < 0 ? -1 : 0);

        double tDeltaX = stepX != 0 ? Math.Abs(1.0 / dx) : double.PositiveInfinity;
        double tDeltaY = stepY != 0 ? Math.Abs(1.0 / dy) : double.PositiveInfinity;
        double tDeltaZ = stepZ != 0 ? Math.Abs(1.0 / dz) : double.PositiveInfinity;

        double tMaxX = stepX > 0 ? (x + 1.0 - startX) / dx : (stepX < 0 ? (startX - x) / -dx : double.PositiveInfinity);
        double tMaxY = stepY > 0 ? (y + 1.0 - startY) / dy : (stepY < 0 ? (startY - y) / -dy : double.PositiveInfinity);
        double tMaxZ = stepZ > 0 ? (z + 1.0 - startZ) / dz : (stepZ < 0 ? (startZ - z) / -dz : double.PositiveInfinity);

        int maxSteps = Math.Abs(endXInt - x) + Math.Abs(endYInt - y) + Math.Abs(endZInt - z) + 3;
        for (int i = 0; i < maxSteps && (x != endXInt || y != endYInt || z != endZInt); i++)
        {
            if (tMaxX <= tMaxY && tMaxX <= tMaxZ)
            {
                if (tMaxX > 1.0)
                {
                    break;
                }
                x += stepX;
                tMaxX += tDeltaX;
            }
            else if (tMaxY <= tMaxZ)
            {
                if (tMaxY > 1.0)
                {
                    break;
                }
                y += stepY;
                tMaxY += tDeltaY;
            }
            else
            {
                if (tMaxZ > 1.0)
                {
                    break;
                }
                z += stepZ;
                tMaxZ += tDeltaZ;
            }

            if (isLiquidAt(x, y, z))
            {
                return true;
            }
        }

        return false;
    }

    public override bool CanCollect(Entity byEntity)
    {
        if (AttachedEntityId != 0L)
        {
            return false;
        }

        return base.CanCollect(byEntity);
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
            _lastX = Pos.X;
            _lastY = Pos.Y;
            _lastZ = Pos.Z;
            _hasLastPos = true;

            if (FiredBy == null)
            {
                long firedById = WatchedAttributes.GetLong("firedBy", 0L);
                if (firedById != 0L)
                {
                    FiredBy = api.World.GetEntityById(firedById);
                }
            }

            if (AttachedEntityId == 0L
                && (Stuck || WatchedAttributes.GetBool("stuck"))
                && ShouldTransitionToCharred(IsLit, World.Calendar.TotalHours, BurnEndTotalHours))
            {
                TransitionToCharredStub();
            }
        }
    }

    public override void OnGameTick(float dt)
    {
        long attachedId = AttachedEntityId;
        if (attachedId != 0L)
        {
            TickAttachedToMob(attachedId, dt);
            return;
        }

        if (Api.Side == EnumAppSide.Server && Stuck && !Collided && collisionTestBox != null
            && !collTester.IsColliding(World.BlockAccessor, collisionTestBox, Pos.XYZ))
        {
            WatchedAttributes.SetBool("stuck", false);
            Stuck = false;
            beforeCollided = false;
        }

        if (Api.Side == EnumAppSide.Server && IsLit && !Stuck)
        {
            if (ItemFlamingArrow.ShouldExtinguishEntity(World, this)
                || (_hasLastPos && PassedThroughNonLavaLiquid(_lastX, _lastY, _lastZ)))
            {
                ExtinguishToUnlit();
            }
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
                if (ItemFlamingArrow.ShouldExtinguishEntity(World, this)
                    || (!Stuck && _hasLastPos && PassedThroughNonLavaLiquid(_lastX, _lastY, _lastZ)))
                {
                    ExtinguishToUnlit();
                    UpdateLastPos();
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
                    Die(EnumDespawnReason.Removed);
                }
            }

            UpdateLastPos();
        }
        else if (IsLit)
        {
            ClientParticleHook?.Invoke(this);
        }
    }

    protected override void IsColliding(EntityPos pos, double impactSpeed)
    {
        if (AttachedEntityId != 0L)
        {
            pos.Motion.Set(0.0, 0.0, 0.0);
            return;
        }

        bool wasBeforeCollided = beforeCollided;
        base.IsColliding(pos, impactSpeed);

        if (Api.Side == EnumAppSide.Server && IsLit && !_blockIgnitionChecked && !wasBeforeCollided && beforeCollided)
        {
            _blockIgnitionChecked = true;
            if (_hasLastPos && PassedThroughNonLavaLiquid(_lastX, _lastY, _lastZ))
            {
                ExtinguishToUnlit();
                return;
            }
            TryIgniteStruckBlock();
        }
    }

    protected override void ImpactOnEntity(Entity target)
    {
        if (Api.Side == EnumAppSide.Server && IsLit && _hasLastPos && PassedThroughNonLavaLiquid(_lastX, _lastY, _lastZ))
        {
            ExtinguishToUnlit();
        }

        bool wasAlive = Alive;
        bool canDamage = wasAlive && Api.Side == EnumAppSide.Server && CanDealDamage(target);
        bool shouldBurn = canDamage && IsLit;
        string fuel = FuelKey;
        string material = MaterialKey;
        long? causeId = FiredBy?.EntityId;

        base.ImpactOnEntity(target);

        if (shouldBurn)
        {
            RegisterBurnHook?.Invoke(target, fuel, causeId);
        }

        if (canDamage && target != null)
        {
            EntityBehaviorEmbeddedArrowheads.AddArrowhead(target, material);
            if (Alive)
            {
                AttachToMob(target);
            }
        }
    }

    public override ItemStack? OnCollected(Entity byEntity)
    {
        if (AttachedEntityId != 0L)
        {
            return null;
        }

        if (IsLit)
        {
            FlamingArrowConfig cfg = ActiveConfig;
            double remaining = BurnMath.ComputeRemainingHours(World.Calendar.TotalHours, BurnEndTotalHours);
            return ItemFlamingArrow.CreateLitStack(World, FuelKey, MaterialKey, remaining, cfg);
        }

        return ItemFlamingArrow.CreateUnlitStack(World, FuelKey, MaterialKey, 1);
    }

    private void TickAttachedToMob(long attachedId, float dt)
    {
        Entity? host = World.GetEntityById(attachedId);
        if (host == null || !host.Alive)
        {
            if (Api.Side == EnumAppSide.Server)
            {
                Die(EnumDespawnReason.Removed);
            }
            return;
        }

        double lx = WatchedAttributes.GetDouble("attachLocalX", 0.0);
        double ly = WatchedAttributes.GetDouble("attachLocalY", 0.3);
        double lz = WatchedAttributes.GetDouble("attachLocalZ", 0.0);
        float yawOff = WatchedAttributes.GetFloat("attachYawOff", 0f);

        var (wx, wy, wz) = ComputeAttachedWorldPosition(host.Pos.X, host.Pos.Y, host.Pos.Z, host.Pos.Yaw, lx, ly, lz);
        Pos.SetPos(wx, wy, wz);
        Pos.Dimension = host.Pos.Dimension;
        Pos.Yaw = host.Pos.Yaw + yawOff;
        Pos.Motion.Set(0.0, 0.0, 0.0);
        Stuck = true;
        Collectible = false;

        if (Api.Side == EnumAppSide.Server)
        {
            if (IsLit)
            {
                if (ItemFlamingArrow.ShouldExtinguishEntity(World, this))
                {
                    ExtinguishToUnlit();
                    return;
                }

                if (ShouldTransitionToCharred(IsLit, World.Calendar.TotalHours, BurnEndTotalHours))
                {
                    Die(EnumDespawnReason.Removed);
                }
            }
            else
            {
                _extinguishedAgeSeconds += dt;
                if (_extinguishedAgeSeconds >= ExtinguishedDespawnSeconds)
                {
                    Die(EnumDespawnReason.Removed);
                }
            }
        }
        else if (IsLit)
        {
            ClientParticleHook?.Invoke(this);
        }
    }

    private void AttachToMob(Entity target)
    {
        double dx = Pos.X - target.Pos.X;
        double dy = Math.Clamp(Pos.Y - target.Pos.Y, 0.1, Math.Max(0.2, target.SelectionBox.Y2 * 0.9));
        double dz = Pos.Z - target.Pos.Z;

        double cos = Math.Cos(-target.Pos.Yaw);
        double sin = Math.Sin(-target.Pos.Yaw);
        double lx = Math.Clamp(dx * cos + dz * sin, -0.35, 0.35);
        double lz = Math.Clamp(-dx * sin + dz * cos, -0.35, 0.35);

        WatchedAttributes.SetLong("attachedEntityId", target.EntityId);
        WatchedAttributes.SetDouble("attachLocalX", lx);
        WatchedAttributes.SetDouble("attachLocalY", dy);
        WatchedAttributes.SetDouble("attachLocalZ", lz);
        WatchedAttributes.SetFloat("attachYawOff", Pos.Yaw - target.Pos.Yaw);
        WatchedAttributes.SetBool("stuck", true);
        WatchedAttributes.MarkAllDirty();

        Stuck = true;
        Collectible = false;
        Pos.Motion.Set(0.0, 0.0, 0.0);
    }

    private void UpdateLastPos()
    {
        _lastX = Pos.X;
        _lastY = Pos.Y;
        _lastZ = Pos.Z;
        _hasLastPos = true;
    }

    private bool PassedThroughNonLavaLiquid(double prevX, double prevY, double prevZ)
    {
        BlockPos probe = new BlockPos(0, 0, 0, Pos.Dimension);
        return PathIntersectsNonLavaLiquid(
            prevX,
            prevY,
            prevZ,
            Pos.X,
            Pos.Y,
            Pos.Z,
            (bx, by, bz) =>
            {
                probe.Set(bx, by, bz);
                return ItemFlamingArrow.IsInNonLavaLiquid(World.BlockAccessor, probe);
            });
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

        Die(EnumDespawnReason.Removed);
    }

    private void TryIgniteStruckBlock()
    {
        FlamingArrowConfig cfg = ActiveConfig;
        IBlockAccessor ba = World.BlockAccessor;
        BlockPos? hitPos = FindStruckBlockPos(ba, out IIgnitable? ignitable, out bool isCombustible);
        if (hitPos == null)
        {
            return;
        }

        IPlayer? shooter = (FiredBy as EntityPlayer)?.Player;
        bool hasUseClaim = shooter != null && World.Claims.TryAccess(shooter, hitPos, EnumBlockAccessFlags.Use);
        bool allowFireSpread = World.Config.GetBool("allowFireSpread", true);

        BlockPos? firePos = FindFirePlacementPos(ba, hitPos);
        bool hasBuildClaim = shooter != null
            && firePos != null
            && World.Claims.TryAccess(shooter, hitPos, EnumBlockAccessFlags.BuildOrBreak)
            && World.Claims.TryAccess(shooter, firePos, EnumBlockAccessFlags.BuildOrBreak);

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
        else if (action == BlockIgnitionAction.PlaceFire && firePos != null && shooter != null)
        {
            Block? fireBlock = World.GetBlock(new AssetLocation("game:fire"));
            if (fireBlock != null)
            {
                ba.SetBlock(fireBlock.BlockId, firePos);
                ba.GetBlockEntity(firePos)?.GetBehavior<BEBehaviorBurning>()?.OnFirePlaced(firePos, hitPos, shooter.PlayerUID);
            }
        }
    }

    private BlockPos? FindFirePlacementPos(IBlockAccessor ba, BlockPos hitPos)
    {
        Block hitBlock = ba.GetBlock(hitPos);
        if (IsFirePlaceableBlock(hitBlock.BlockId, hitBlock.Replaceable))
        {
            BlockPos above = hitPos.UpCopy();
            Block aboveBlock = ba.GetBlock(above);
            return IsFirePlaceableBlock(aboveBlock.BlockId, aboveBlock.Replaceable) ? above : hitPos;
        }

        BlockPos arrowCell = Pos.AsBlockPos;
        if (!arrowCell.Equals(hitPos))
        {
            Block arrowBlock = ba.GetBlock(arrowCell);
            if (IsFirePlaceableBlock(arrowBlock.BlockId, arrowBlock.Replaceable))
            {
                return arrowCell;
            }
        }

        BlockPos upPos = hitPos.UpCopy();
        Block upBlock = ba.GetBlock(upPos);
        if (IsFirePlaceableBlock(upBlock.BlockId, upBlock.Replaceable))
        {
            return upPos;
        }

        foreach (BlockFacing facing in BlockFacing.ALLFACES)
        {
            BlockPos cand = hitPos.AddCopy(facing);
            Block candBlock = ba.GetBlock(cand);
            if (IsFirePlaceableBlock(candBlock.BlockId, candBlock.Replaceable))
            {
                return cand;
            }
        }

        return null;
    }

    private BlockPos? FindStruckBlockPos(IBlockAccessor ba, out IIgnitable? foundIgnitable, out bool foundCombustible)
    {
        foundIgnitable = null;
        foundCombustible = false;

        var candidates = new List<BlockPos>(10);
        void AddUnique(BlockPos p)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Equals(p))
                {
                    return;
                }
            }
            candidates.Add(p);
        }

        BlockPos basePos = Pos.AsBlockPos;
        AddUnique(basePos);

        Vec3d dir = motionBeforeCollide.LengthSq() > 0.0001
            ? motionBeforeCollide.Clone().Normalize()
            : (Pos.Motion.LengthSq() > 0.0001 ? Pos.Motion.Clone().Normalize() : new Vec3d(0, -1, 0));

        foreach (double step in new[] { 0.15, 0.35, 0.60 })
        {
            AddUnique(Pos.XYZ.AddCopy(dir.X * step, dir.Y * step, dir.Z * step).AsBlockPos);
        }

        foreach (BlockFacing facing in BlockFacing.ALLFACES)
        {
            AddUnique(basePos.AddCopy(facing));
        }

        BlockPos? firstCombustiblePos = null;
        foreach (BlockPos pos in candidates)
        {
            Block block = ba.GetBlock(pos);
            if (block.BlockId == 0 || block.IsLiquid())
            {
                continue;
            }

            IIgnitable? ignitable = block.GetInterface<IIgnitable>(World, pos);
            if (ignitable != null)
            {
                foundIgnitable = ignitable;
                return pos;
            }

            if (firstCombustiblePos == null && GetBlockBurnDuration(block, pos) > 0f)
            {
                firstCombustiblePos = pos;
                foundCombustible = true;
            }
        }

        return firstCombustiblePos;
    }

    private float GetBlockBurnDuration(Block block, BlockPos pos)
    {
        float? props = block.GetCombustibleProperties(World, null, pos)?.BurnDuration;
        if (props.HasValue && props.Value > 0f)
        {
            return props.Value;
        }

        return block.GetInterface<ICombustible>(World, pos)?.GetBurnDuration(World, pos) ?? 0f;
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
