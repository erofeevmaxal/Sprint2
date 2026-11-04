using Sprint2.Affiliation;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    [RequireComponent(typeof(RobotIdleView))]
    public sealed class RobotEntityView : MonoBehaviour
    {
        [Range(0, 1)] public int Player;
        [Min(0)] public int Slot;

        private World world;
        private Entity entity;
        private EntityQuery query;
        private RobotIdleView appearance;

        private void Awake() => appearance = GetComponent<RobotIdleView>();

        private void LateUpdate()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                query = world.EntityManager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform), typeof(ColorAffiliation));
            }

            if (entity == Entity.Null || !world.EntityManager.Exists(entity))
            {
                entity = Entity.Null;
                using var entities = query.ToEntityArray(Allocator.Temp);
                foreach (var candidate in entities)
                {
                    var identity = world.EntityManager.GetComponentData<RobotIdentity>(candidate);
                    if (identity.Player == Player && identity.Slot == Slot)
                    {
                        entity = candidate;
                        break;
                    }
                }
            }

            if (entity == Entity.Null) return;
            var pose = world.EntityManager.GetComponentData<LocalTransform>(entity);
            appearance.SetColor(world.EntityManager.GetComponentData<ColorAffiliation>(entity).Color);
            transform.SetPositionAndRotation(new Vector3(pose.Position.x, pose.Position.y, transform.position.z), pose.Rotation);
        }

        private void OnDisable() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) query.Dispose();
            world = null;
            entity = Entity.Null;
        }
    }
}
