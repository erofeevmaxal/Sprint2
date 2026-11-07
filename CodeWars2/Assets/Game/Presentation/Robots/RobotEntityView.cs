using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    [RequireComponent(typeof(RobotIdleView))]
    [ExecuteAlways]
    public sealed class RobotEntityView : MonoBehaviour
    {
        [Range(0, 1)] public int Player;
        [Min(0)] public int Slot;

        private World world;
        private Entity entity;
        private EntityQuery query;
        private RobotIdleView appearance;
        private RobotEquipmentView equipmentView;

        private void Awake()
        {
            appearance = GetComponent<RobotIdleView>();
            equipmentView = GetComponent<RobotEquipmentView>();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
#if UNITY_EDITOR
                UpdateEditorPose();
#endif
                return;
            }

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
            if (equipmentView != null && world.EntityManager.HasComponent<RobotEquipment>(entity))
            {
                equipmentView.Show(world.EntityManager.GetComponentData<RobotEquipment>(entity).Kind);
            }
        }

#if UNITY_EDITOR
        private void UpdateEditorPose()
        {
            if (gameObject.scene.name != "Main") return;
            foreach (var body in FindObjectsByType<RobotBodyAuthoring>(FindObjectsSortMode.None))
            {
                if (body.gameObject.scene.name != "Simulation" || body.Player != Player || body.Slot != Slot) continue;

                var position = body.transform.position;
                position.z = transform.position.z;
                var rotation = body.transform.rotation;
                if (transform.position != position || transform.rotation != rotation)
                {
                    transform.SetPositionAndRotation(position, rotation);
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
                }
                return;
            }
        }
#endif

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
