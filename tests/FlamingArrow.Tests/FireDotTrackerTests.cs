using System.Collections.Generic;
using FlamingArrow.Domain;
using Xunit;

namespace FlamingArrow.Tests;

public class FireDotTrackerTests
{
    [Fact]
    public void ApplyOrRefresh_NeverDowngradesStrongerOrLongerBurn()
    {
        var tracker = new FireDotTracker();
        tracker.ApplyOrRefresh(entityId: 42, durationSeconds: 14.0, totalDps: 2.25f, causeEntityId: 1);
        tracker.ApplyOrRefresh(entityId: 42, durationSeconds: 4.0, totalDps: 1.0f, causeEntityId: 2);

        float recordedBonus = -1f;
        bool recordedVanillaFire = false;
        tracker.Tick(
            0.5f,
            _ => (alive: true, inWater: false),
            (_, bonusDps, useVanillaFire, _, _) =>
            {
                recordedBonus = bonusDps;
                recordedVanillaFire = useVanillaFire;
            });

        Assert.Equal(1, tracker.ActiveCount);
        Assert.True(recordedVanillaFire);
        Assert.Equal(1.75f * 0.5f, recordedBonus, precision: 3);
    }

    [Fact]
    public void Tick_ComputesTotalDpsMinusVanillaFire_AndHandlesSubHalfDps()
    {
        var tracker = new FireDotTracker();
        tracker.ApplyOrRefresh(10, 8.0, 2.25f, 1);
        tracker.ApplyOrRefresh(11, 8.0, 0.25f, 1);
        tracker.ApplyOrRefresh(12, 8.0, 0.0f, 1);

        var ticks = new Dictionary<long, (float bonus, bool vanillaFire)>();
        tracker.Tick(
            0.5f,
            _ => (true, false),
            (id, bonus, vanillaFire, _, _) => ticks[id] = (bonus, vanillaFire));

        Assert.True(ticks[10].vanillaFire);
        Assert.Equal(1.75f * 0.5f, ticks[10].bonus, precision: 3);

        Assert.False(ticks[11].vanillaFire);
        Assert.Equal(0.25f * 0.5f, ticks[11].bonus, precision: 3);

        Assert.False(ticks[12].vanillaFire);
        Assert.Equal(0.0f, ticks[12].bonus, precision: 3);
    }

    [Fact]
    public void Tick_ExtinguishesImmediatelyInWaterOrWhenDead()
    {
        var tracker = new FireDotTracker();
        tracker.ApplyOrRefresh(1, 10.0, 1.5f, 99);
        tracker.ApplyOrRefresh(2, 10.0, 1.5f, 99);

        var cleared = new List<long>();
        tracker.Tick(
            0.5f,
            id => id == 1 ? (alive: true, inWater: true) : (alive: false, inWater: false),
            (id, _, _, clearVanillaFire, _) =>
            {
                if (clearVanillaFire) cleared.Add(id);
            });

        Assert.Equal(0, tracker.ActiveCount);
        Assert.Contains(1L, cleared);
        Assert.Contains(2L, cleared);
    }

    [Fact]
    public void Tick_ScalesBonusDamageByEffectiveDeltaTime()
    {
        var tracker = new FireDotTracker();
        tracker.ApplyOrRefresh(50, durationSeconds: 1.0, totalDps: 2.5f, causeEntityId: 1);

        float damageTick1 = 0f;
        tracker.Tick(0.75f, _ => (true, false), (_, dmg, _, _, _) => damageTick1 = dmg);
        Assert.Equal(2.0f * 0.75f, damageTick1, precision: 3);

        // Remaining is 0.25s; a 0.5s tick should only deal 0.25s worth of bonus damage
        float damageTick2 = 0f;
        tracker.Tick(0.5f, _ => (true, false), (_, dmg, _, clear, _) => { if (!clear) damageTick2 = dmg; });
        Assert.Equal(2.0f * 0.25f, damageTick2, precision: 3);
        Assert.Equal(0, tracker.ActiveCount);
    }
}
