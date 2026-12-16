using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Sprint2.WorldObjects.Selection;
using Unity.Physics;
using UnityEngine;

namespace Sprint2.Arena
{
    [RequireComponent(typeof(MeshFilter))]
    public sealed class ArenaDividerAuthoring : MonoBehaviour
    {
        public bool Rotates;
        public bool Concave;
        public GateInterior Interior;
        public int ObjectId;

        private sealed class DividerBaker : Baker<ArenaDividerAuthoring>
        {
            public override void Bake(ArenaDividerAuthoring authoring)
            {
                var mesh = GetComponent<MeshFilter>().sharedMesh;
                DependsOn(mesh);
                var entity = GetEntity(TransformUsageFlags.Dynamic | TransformUsageFlags.WorldSpace |
                    TransformUsageFlags.NonUniformScale);
                AddComponent<ArenaDivider>(entity);
                if (authoring.Rotates)
                {
                    AddComponent(entity, new PivotGate
                    {
                        Interior = authoring.Interior,
                        Horizontal = Mathf.Abs(authoring.transform.up.x) > 0.5f
                    });
                    AddComponent(entity, new ObjectReferenceId { Value = authoring.ObjectId });
                }

                var shape = AddBuffer<WallShapeTriangle>(entity);
                var footprint = AddBuffer<ArenaWallTriangle>(entity);
                var collider = WallShapeBaking.Bake(mesh, authoring.transform, !authoring.Concave, shape, footprint);
                AddBlobAsset(ref collider, out _);
                AddComponent(entity, new PhysicsCollider { Value = collider });
                AddSharedComponent(entity, new PhysicsWorldIndex());

                // Keep the pivot at the mesh origin, with angular velocity expressed in arena axes.
                AddComponent(entity, PhysicsMass.CreateKinematic(MassProperties.UnitSphere));
                AddComponent<PhysicsVelocity>(entity);
                AddComponent(entity, new PhysicsGravityFactor { Value = 0 });
            }
        }
    }
}
