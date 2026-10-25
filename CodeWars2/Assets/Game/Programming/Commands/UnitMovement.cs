using Sprint2.Board;
using Sprint2.Flags;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Commands
{
    public static class UnitMovement
    {
        public static void Begin(EntityManager manager, Entity entity, float3 target, quaternion rotation, int round)
        {
            var transform = manager.GetComponentData<LocalTransform>(entity);
            manager.SetComponentData(entity, new UnitMotion
            {
                Round = round, Active = true, From = transform.Position, To = target,
                FromRotation = transform.Rotation, ToRotation = rotation
            });
        }

        public static bool TryMove(EntityManager manager, Entity self, NativeArray<Entity> entities,
            int2 direction, float step, int round)
        {
            var transform = manager.GetComponentData<LocalTransform>(self);
            float3 offset = new float3(direction.x, 0, direction.y) * step;
            float3 target = transform.Position + offset;
            bool allowed = GridCoordinates.Inside(GridCoordinates.FromWorld(target, step));
            Entity pushed = Entity.Null;

            // Reserve both ends of moving units, including units pushed by another program.
            foreach (var other in entities)
            {
                if (other == self || !Occupies(manager, other, target, step, round)) continue;
                var motion = manager.GetComponentData<UnitMotion>(other);
                if (motion.Round == round && motion.Active) allowed = false;
                if (pushed != Entity.Null) allowed = false;
                pushed = other;
            }

            float3 pushTarget = target + offset;
            if (pushed != Entity.Null)
            {
                allowed &= GridCoordinates.Inside(GridCoordinates.FromWorld(pushTarget, step));
                foreach (var other in entities)
                    if (other != self && other != pushed && Occupies(manager, other, pushTarget, step, round)) allowed = false;
            }

            // A blocked action still takes one action interval and then the program continues.
            Begin(manager, self, allowed ? target : transform.Position, transform.Rotation, round);
            if (allowed && pushed != Entity.Null)
            {
                FlagCarry.Drop(manager, pushed, entities);
                Begin(manager, pushed, pushTarget, manager.GetComponentData<LocalTransform>(pushed).Rotation, round);
            }
            return allowed;
        }

        private static bool Occupies(EntityManager manager, Entity entity, float3 target, float step, int round)
        {
            if (manager.HasComponent<FlagState>(entity)) return false;
            var motion = manager.GetComponentData<UnitMotion>(entity);
            var cell = GridCoordinates.FromWorld(target, step).Coordinates;
            if (motion.Round == round && motion.Active)
                return math.all(cell == GridCoordinates.FromWorld(motion.From, step).Coordinates) ||
                    math.all(cell == GridCoordinates.FromWorld(motion.To, step).Coordinates);
            return math.all(cell == GridCoordinates.FromWorld(manager.GetComponentData<LocalTransform>(entity).Position, step).Coordinates);
        }
    }
}
