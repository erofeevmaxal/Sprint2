using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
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
        private RobotEquipmentView equipmentView;
        private Pose startPose;

        private void Awake()
        {
            appearance = GetComponent<RobotIdleView>();
            equipmentView = GetComponent<RobotEquipmentView>();
            startPose = new Pose(transform.position, transform.rotation);
        }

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
                        ApplyStartPose(candidate);
                        entity = candidate;
                        break;
                    }
                }
            }

            if (entity == Entity.Null) return;
            var pose = world.EntityManager.GetComponentData<LocalTransform>(entity);
            appearance.SetColor(world.EntityManager.GetComponentData<ColorAffiliation>(entity).Color);
            transform.SetPositionAndRotation(new Vector3(pose.Position.x, pose.Position.y, transform.position.z), pose.Rotation);
            if (equipmentView != null && world.EntityManager.HasComponent<RobotEquipment>(entity))
            {
                var velocity = world.EntityManager.GetComponentData<PhysicsVelocity>(entity).Linear;
                equipmentView.Show(world.EntityManager.GetComponentData<RobotEquipment>(entity).Kind,
                    new Vector2(velocity.x, velocity.y));
            }
        }

        private void ApplyStartPose(Entity robot)
        {
            var pose = world.EntityManager.GetComponentData<LocalTransform>(robot);
            pose.Position.x = startPose.position.x;
            pose.Position.y = startPose.position.y;
            pose.Rotation = startPose.rotation;
            world.EntityManager.SetComponentData(robot, pose);
        }

        private void OnDisable()
        {
            if (equipmentView != null) equipmentView.Show(ModuleKind.None);
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) query.Dispose();
            world = null;
            entity = Entity.Null;
            if (equipmentView != null) equipmentView.Show(ModuleKind.None);
        }
    }
}
