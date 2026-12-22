using FlamingArrow.Domain;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace FlamingArrow.Entities;

public class EntityCharredArrow : EntityProjectile
{
    public string MaterialKey
    {
        get
        {
            string? mat = Code?.EndVariant();
            if (!string.IsNullOrEmpty(mat))
            {
                return mat;
            }
            return WatchedAttributes.GetString("material", "flint");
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
    }

    public override ItemStack? OnCollected(Entity byEntity)
    {
        Item? arrowhead = World.GetItem(new AssetLocation(ArrowConstants.VanillaArrowheadCode(MaterialKey)));
        if (arrowhead != null)
        {
            return new ItemStack(arrowhead);
        }

        return base.OnCollected(byEntity);
    }
}
