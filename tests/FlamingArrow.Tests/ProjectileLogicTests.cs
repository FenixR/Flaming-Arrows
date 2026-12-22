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
}
