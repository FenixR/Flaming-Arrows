using FlamingArrow.Domain;
using FlamingArrow.Entities;
using Xunit;

namespace FlamingArrow.Tests;

public class ProjectileLogicTests
{
    [Theory]
    [InlineData(true, 100.0, 99.5, true)]
    [InlineData(true, 100.0, 100.0, true)]
    [InlineData(true, 100.0, 105.0, false)]
    [InlineData(false, 100.0, 90.0, false)]
    public void ShouldTransitionToCharred_TrueOnReloadWhenBurnExpired(
        bool isLit,
        double nowTotalHours,
        double burnEndTotalHours,
        bool expected)
    {
        Assert.Equal(expected, EntityFlamingArrow.ShouldTransitionToCharred(isLit, nowTotalHours, burnEndTotalHours));
    }

    [Fact]
    public void ApplyImpactEffects_RegistersDotEvenWhenArrowBreaks()
    {
        var tracker = new FireDotTracker();

        // Simulate arrow breaking on impact: shouldBurn captured before base.ImpactOnEntity(target)
        bool registered = EntityFlamingArrow.TryRegisterImpactDot(
            shouldBurn: true,
            targetEntityId: 777,
            durationSeconds: 14.0,
            totalDps: 2.25f,
            causeEntityId: 123,
            tracker: tracker);

        Assert.True(registered);
        Assert.Equal(1, tracker.ActiveCount);
    }

    [Theory]
    [InlineData(true, true, true, false, false, false, BlockIgnitionAction.IgniteIgnitable)]
    [InlineData(true, false, true, true, true, true, BlockIgnitionAction.None)] // IIgnitable exists, Use claim denied -> do not fall back to placing fire
    [InlineData(false, false, true, true, true, true, BlockIgnitionAction.PlaceFire)]
    [InlineData(false, false, true, true, false, true, BlockIgnitionAction.None)] // allowFireSpread=false
    [InlineData(false, false, true, true, true, false, BlockIgnitionAction.None)] // BuildOrBreak claim denied
    [InlineData(false, false, false, true, true, true, BlockIgnitionAction.None)] // AllowBlockIgnition=false
    public void SelectBlockIgnitionAction_PrefersIgnitableBeforeCombustible_AndRespectsClaimsAndFireSpread(
        bool isIgnitableBlock,
        bool hasUseClaim,
        bool allowBlockIgnition,
        bool isCombustible,
        bool allowFireSpread,
        bool hasBuildClaim,
        BlockIgnitionAction expected)
    {
        var action = EntityFlamingArrow.SelectBlockIgnitionAction(
            allowIgnitableLighting: true,
            isIgnitableBlock: isIgnitableBlock,
            hasUseClaim: hasUseClaim,
            allowBlockIgnition: allowBlockIgnition,
            isCombustible: isCombustible,
            allowFireSpread: allowFireSpread,
            hasBuildClaim: hasBuildClaim);

        Assert.Equal(expected, action);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SelectBlockIgnitionAction_DeniesWhenClaimsFalse(bool isIgnitableBlock)
    {
        var action = EntityFlamingArrow.SelectBlockIgnitionAction(
            allowIgnitableLighting: true,
            isIgnitableBlock: isIgnitableBlock,
            hasUseClaim: false,
            allowBlockIgnition: true,
            isCombustible: true,
            allowFireSpread: true,
            hasBuildClaim: false);

        Assert.Equal(BlockIgnitionAction.None, action);
    }

    [Fact]
    public void PathIntersectsNonLavaLiquid_DetectsWaterBlockSkippedBetweenTicks()
    {
        // Arrow tunnels from x=0.2 to x=3.8 in a single tick across water at (2, 10, 0)
        bool hit = EntityFlamingArrow.PathIntersectsNonLavaLiquid(
            0.2, 10.5, 0.5,
            3.8, 10.5, 0.5,
            (x, y, z) => x == 2 && y == 10 && z == 0);

        Assert.True(hit);
    }

    [Fact]
    public void PathIntersectsNonLavaLiquid_DetectsThinDiagonalCornerGraze()
    {
        // Segment passes diagonally through only the corner of voxel (1, 10, 1) for ~0.04 blocks
        bool hit = EntityFlamingArrow.PathIntersectsNonLavaLiquid(
            0.95, 10.5, 1.08,
            1.08, 10.5, 0.95,
            (x, y, z) => x == 1 && y == 10 && z == 1);

        Assert.True(hit);
    }

    [Fact]
    public void PathIntersectsNonLavaLiquid_DetectsWaterAtVeryHighSpeed()
    {
        bool hit = EntityFlamingArrow.PathIntersectsNonLavaLiquid(
            0.1, 10.5, 0.5,
            50.9, 10.5, 0.5,
            (x, y, z) => x == 27 && y == 10 && z == 0);

        Assert.True(hit);
    }

    [Fact]
    public void PathIntersectsNonLavaLiquid_ReturnsFalseWhenPathMissesWater()
    {
        bool hit = EntityFlamingArrow.PathIntersectsNonLavaLiquid(
            0.2, 11.5, 0.5,
            3.8, 11.5, 0.5,
            (x, y, z) => x == 2 && y == 10 && z == 0);

        Assert.False(hit);
    }
}
