using System;
using FlamingArrow.Entities;
using Xunit;

namespace FlamingArrow.Tests;

public class EmbeddedArrowheadsTests
{
    [Fact]
    public void GroupMaterials_AggregatesCountsDeterministically()
    {
        var counts = EntityBehaviorEmbeddedArrowheads.GroupMaterials(new[] { "copper", "steel", "copper", "flint" });

        Assert.Equal(3, counts.Count);
        Assert.Equal(2, counts["copper"]);
        Assert.Equal(1, counts["steel"]);
        Assert.Equal(1, counts["flint"]);
    }

    [Fact]
    public void ComputeAttachedWorldPosition_RotatesLocalOffsetByHostYaw()
    {
        // With hostYaw = pi/2, local (1, 0.5, 0) rotates to (0, 0.5, -1) or (0, 0.5, 1)
        // using standard yaw rotation: x' = lx * cos(yaw) + lz * sin(yaw), z' = -lx * sin(yaw) + lz * cos(yaw)
        var (wx, wy, wz) = EntityFlamingArrow.ComputeAttachedWorldPosition(
            hostX: 10.0, hostY: 20.0, hostZ: 30.0,
            hostYaw: (float)(Math.PI / 2.0),
            localX: 1.0, localY: 0.5, localZ: 0.0);

        Assert.Equal(10.0, wx, precision: 3);
        Assert.Equal(20.5, wy, precision: 3);
        Assert.Equal(29.0, wz, precision: 3);
    }

    [Theory]
    [InlineData(0, 0, true)]          // Air
    [InlineData(123, 6000, true)]     // Tallgrass / replaceable plant
    [InlineData(123, 6500, true)]     // Highly replaceable
    [InlineData(123, 500, false)]     // Log / wood
    [InlineData(123, 0, false)]       // Solid planks
    public void IsFirePlaceableBlock_AllowsAirAndReplaceablePlants(int blockId, int replaceable, bool expected)
    {
        Assert.Equal(expected, EntityFlamingArrow.IsFirePlaceableBlock(blockId, replaceable));
    }
}
