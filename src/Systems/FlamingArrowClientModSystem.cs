using FlamingArrow.Entities;
using FlamingArrow.Items;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace FlamingArrow.Systems;

public sealed class FlamingArrowClientModSystem : ModSystem
{
    private ICoreAPI? _api;
    private long _clientTickListenerId;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        base.StartClientSide(api);
        _api = api;
        ItemFlamingArrow.ClientIgniteStepParticleHook = SpawnIgniteStepParticles;
        EntityFlamingArrow.ClientParticleHook = SpawnEntityFlameParticles;
        BowDrawIgnitionPatch.ClientDrawIgnitionHook = SpawnBowDrawParticles;
        _clientTickListenerId = api.Event.RegisterGameTickListener(OnClientTick, 120);
    }

    public override void Dispose()
    {
        if (_clientTickListenerId != 0 && _api != null)
        {
            _api.Event.UnregisterGameTickListener(_clientTickListenerId);
            _clientTickListenerId = 0;
        }
        _api = null;
        ItemFlamingArrow.ClientIgniteStepParticleHook = null;
        EntityFlamingArrow.ClientParticleHook = null;
        BowDrawIgnitionPatch.ClientDrawIgnitionHook = null;
        base.Dispose();
    }

    private void OnClientTick(float dt)
    {
        if (_api?.World is not IClientWorldAccessor clientWorld)
        {
            return;
        }

        foreach (Entity? entity in clientWorld.LoadedEntities.Values)
        {
            if (entity == null || !entity.Alive)
            {
                continue;
            }

            if (entity.WatchedAttributes.GetBool("flamingarrowSubFire"))
            {
                Vec3d center = entity.Pos.XYZ.AddCopy(0.0, entity.SelectionBox.Y2 * 0.5, 0.0);
                SpawnFlameBurst(clientWorld, center, 1);
            }

            if (entity is EntityItem entityItem
                && entityItem.Itemstack?.Collectible is ItemFlamingArrow groundArrow
                && groundArrow.IsLitVariant)
            {
                SpawnHeldOrGroundFlame(clientWorld, entityItem.Pos.XYZ.AddCopy(0.0, 0.12, 0.0));
            }
            else if (entity is EntityPlayer player)
            {
                SpawnPlayerHeldArrowParticles(clientWorld, player);
            }
        }
    }

    private static void SpawnPlayerHeldArrowParticles(IClientWorldAccessor world, EntityPlayer player)
    {
        bool rightLit = player.RightHandItemSlot?.Itemstack?.Collectible is ItemFlamingArrow ra && ra.IsLitVariant;
        bool leftLit = player.LeftHandItemSlot?.Itemstack?.Collectible is ItemFlamingArrow la && la.IsLitVariant;

        if (!rightLit && !leftLit)
        {
            return;
        }

        Vec3d eyePos = player.Pos.XYZ.AddCopy(0.0, player.LocalEyePos.Y - 0.18, 0.0);
        if (rightLit)
        {
            Vec3d rightPos = eyePos.AheadCopy(0.55, player.Pos.Pitch, player.Pos.Yaw)
                .AheadCopy(0.22, 0f, player.Pos.Yaw + GameMath.PIHALF);
            SpawnHeldOrGroundFlame(world, rightPos);
        }

        if (leftLit)
        {
            Vec3d leftPos = eyePos.AheadCopy(0.55, player.Pos.Pitch, player.Pos.Yaw)
                .AheadCopy(0.22, 0f, player.Pos.Yaw - GameMath.PIHALF);
            SpawnHeldOrGroundFlame(world, leftPos);
        }
    }

    private static void SpawnIgniteStepParticles(IWorldAccessor world, BlockPos blockPos, Vec3d hitPos)
    {
        var rand = world.Rand;
        Vec3d pos = blockPos.ToVec3d().Add(hitPos).Add(
            rand.NextDouble() * 0.25 - 0.125,
            rand.NextDouble() * 0.25 - 0.125,
            rand.NextDouble() * 0.25 - 0.125);

        SpawnFlameBurst(world, pos, 2);
    }

    private static void SpawnBowDrawParticles(EntityAgent byEntity)
    {
        if (byEntity.World.Rand.NextDouble() > 0.35)
        {
            return;
        }

        Vec3d ahead = byEntity.Pos.XYZ.AddCopy(0.0, byEntity.LocalEyePos.Y - 0.15, 0.0)
            .Ahead(0.55, byEntity.Pos.Pitch, byEntity.Pos.Yaw);
        SpawnFlameBurst(byEntity.World, ahead, 1);
    }

    private static void SpawnEntityFlameParticles(EntityFlamingArrow arrow)
    {
        var rand = arrow.World.Rand;
        if (rand.NextDouble() > 0.45)
        {
            return;
        }

        SpawnHeldOrGroundFlame(arrow.World, arrow.Pos.XYZ);
    }

    private static void SpawnHeldOrGroundFlame(IWorldAccessor world, Vec3d pos)
    {
        var flame = new SimpleParticleProperties(
            1f, 2f,
            ColorUtil.ToRgba(220, 255, 160, 40),
            pos.AddCopy(-0.04, -0.04, -0.04),
            pos.AddCopy(0.04, 0.04, 0.04),
            new Vec3f(-0.05f, 0.15f, -0.05f),
            new Vec3f(0.05f, 0.35f, 0.05f),
            0.25f,
            0f,
            0.18f, 0.3f,
            EnumParticleModel.Quad);
        flame.VertexFlags = 128;
        flame.SelfPropelled = true;
        world.SpawnParticles(flame);

        if (world.Rand.NextDouble() < 0.3)
        {
            var smoke = new SimpleParticleProperties(
                1f, 1f,
                ColorUtil.ToRgba(140, 70, 70, 70),
                pos.AddCopy(0, 0, 0),
                pos.AddCopy(0.02, 0.05, 0.02),
                new Vec3f(-0.03f, 0.15f, -0.03f),
                new Vec3f(0.03f, 0.25f, 0.03f),
                0.7f,
                -0.02f,
                0.2f, 0.35f,
                EnumParticleModel.Quad);
            world.SpawnParticles(smoke);
        }
    }

    private static void SpawnFlameBurst(IWorldAccessor world, Vec3d pos, int count)
    {
        var particles = new SimpleParticleProperties(
            count, count,
            ColorUtil.ToRgba(230, 255, 140, 30),
            pos.AddCopy(-0.05, -0.05, -0.05),
            pos.AddCopy(0.05, 0.05, 0.05),
            new Vec3f(-0.15f, 0.2f, -0.15f),
            new Vec3f(0.15f, 0.5f, 0.15f),
            0.22f,
            0f,
            0.2f, 0.35f,
            EnumParticleModel.Quad);
        particles.VertexFlags = 128;
        world.SpawnParticles(particles);
    }
}
