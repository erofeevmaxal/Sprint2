using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Arena
{
    [RequireComponent(typeof(MeshFilter))]
    public sealed class ArenaCollisionAuthoring : MonoBehaviour
    {
        private sealed class CollisionBaker : Baker<ArenaCollisionAuthoring>
        {
            public override void Bake(ArenaCollisionAuthoring authoring)
            {
                var mesh = GetComponent<MeshFilter>().sharedMesh;
                DependsOn(mesh);
                foreach (var ancestor in GetComponentsInParent<Transform>()) DependsOn(ancestor);

                float4x4 worldFromMesh = GetComponent<Transform>().localToWorldMatrix;
                var bodyPose = Unity.Physics.Math.DecomposeRigidBodyTransform(worldFromMesh);
                var bodyFromMesh = math.mul(math.inverse(new float4x4(bodyPose)), worldFromMesh);
                var collider = ArenaColliderGeometry.Create(mesh, bodyFromMesh);
                AddBlobAsset(ref collider, out _);

                // Physics uses a rigid pose. Bake scale/shear into its geometry while
                // the same entity renders the mesh through PostTransformMatrix.
                var entity = GetEntity(TransformUsageFlags.ManualOverride);
                AddComponent(entity, LocalTransform.FromPositionRotation(bodyPose.pos, bodyPose.rot));
                AddComponent(entity, new LocalToWorld { Value = worldFromMesh });
                AddComponent(entity, new PostTransformMatrix { Value = bodyFromMesh });
                AddComponent(entity, new PhysicsCollider { Value = collider });
                AddSharedComponent(entity, new PhysicsWorldIndex());
            }
        }
    }
}
