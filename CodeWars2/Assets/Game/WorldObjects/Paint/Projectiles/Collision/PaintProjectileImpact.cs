using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace Sprint2.WorldObjects.Paint
{
    internal static class PaintProjectileImpact
    {
        private const float FigureImpulse = 75;

        public static bool Reflects(EntityManager manager, Entity target, AffiliationColor color, bool arenaWall)
        {
            bool figure = manager.HasComponent<WallPaint>(target);
            bool building = manager.HasComponent<WorldObject>(target) &&
                ArenaPlacement.IsBuilding(manager.GetComponentData<WorldObject>(target).Type);
            if (!figure && !building) return arenaWall;

            return manager.HasComponent<ColorAffiliation>(target) &&
                manager.GetComponentData<ColorAffiliation>(target).Color == color;
        }

        public static bool PaintFigure(EntityManager manager, Entity target, AffiliationColor color, int strength, float2 direction)
        {
            if (!manager.HasComponent<WallPaint>(target)) return false;

            if (manager.HasComponent<PhysicsVelocity>(target) && manager.HasComponent<PhysicsMass>(target))
            {
                var velocity = manager.GetComponentData<PhysicsVelocity>(target);
                float inverseMass = manager.GetComponentData<PhysicsMass>(target).InverseMass;
                velocity.Linear += new float3(direction * FigureImpulse * inverseMass, 0);
                manager.SetComponentData(target, velocity);
            }

            var paint = manager.GetComponentData<WallPaint>(target);
            var owner = paint.Add(color, math.max(1, strength));
            manager.SetComponentData(target, paint);
            manager.SetComponentData(target, new ColorAffiliation { Color = owner });
            return true;
        }
    }
}
