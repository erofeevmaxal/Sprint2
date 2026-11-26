using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Extensions;

namespace Sprint2.WorldObjects.Paint
{
    internal static class PaintProjectileImpact
    {
        public static void PushFigure(EntityManager manager, Entity target, float2 direction, float impulse)
        {
            if (impulse <= 0 || !manager.HasComponent<WallPaint>(target) ||
                !manager.HasComponent<PhysicsMass>(target) || !manager.HasComponent<PhysicsVelocity>(target)) return;

            var velocity = manager.GetComponentData<PhysicsVelocity>(target);
            velocity.ApplyLinearImpulse(manager.GetComponentData<PhysicsMass>(target), new float3(direction * impulse, 0));
            manager.SetComponentData(target, velocity);
        }

        public static bool Reflects(EntityManager manager, Entity target, AffiliationColor color, bool arenaWall,
            int paintRadius)
        {
            if (manager.HasComponent<WallPaint>(target))
                return manager.GetComponentData<WallPaint>(target).IsFullOf(color);

            if (paintRadius != 0) return false;

            bool building = manager.HasComponent<WorldObject>(target) &&
                ArenaPlacement.IsBuilding(manager.GetComponentData<WorldObject>(target).Type);
            if (!building) return arenaWall;

            return manager.HasComponent<ColorAffiliation>(target) &&
                manager.GetComponentData<ColorAffiliation>(target).Color == color;
        }

        public static bool PaintFigure(EntityManager manager, Entity target, AffiliationColor color, int strength)
        {
            if (!manager.HasComponent<WallPaint>(target)) return false;

            var paint = manager.GetComponentData<WallPaint>(target);
            var owner = paint.Add(color, System.Math.Max(1, strength));
            manager.SetComponentData(target, paint);
            manager.SetComponentData(target, new ColorAffiliation { Color = owner });
            return true;
        }
    }
}
