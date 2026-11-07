using Sprint2.Arena.Cells;
using Sprint2.Presentation.Arena;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Arena
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
    public sealed class ArenaCollisionAuthoring : MonoBehaviour
    {
        private void Update() => ArenaPlacement.SnapInScene(transform, CellCoordinates.BuildingSide, ArenaRenderOrder.WallDepth);

        private sealed class CollisionBaker : Baker<ArenaCollisionAuthoring>
        {
            public override void Bake(ArenaCollisionAuthoring authoring)
            {
                var mesh = GetComponent<MeshFilter>().sharedMesh;
                DependsOn(mesh);
                foreach (var ancestor in GetComponentsInParent<Transform>()) DependsOn(ancestor);

                float4x4 worldFromMesh = GetComponent<Transform>().localToWorldMatrix;
                var entity = GetEntity(TransformUsageFlags.Renderable);
                var footprint = AddBuffer<ArenaWallTriangle>(entity);
                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var a = math.transform(worldFromMesh, vertices[indices[i]]).xy;
                    var b = math.transform(worldFromMesh, vertices[indices[i + 1]]).xy;
                    var c = math.transform(worldFromMesh, vertices[indices[i + 2]]).xy;
                    if (math.abs(math.determinant(new float2x2(b - a, c - a))) <= 1e-6f) continue;

                    footprint.Add(new ArenaWallTriangle { A = a, B = b, C = c });
                }
            }
        }
    }
}
