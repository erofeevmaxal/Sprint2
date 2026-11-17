using System;
using System.Collections.Generic;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    internal sealed class ArenaNavigationSources : IDisposable
    {
        private readonly Mesh obstacles = new Mesh { name = "Current wall navigation" };
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> indices = new List<int>();
        private readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();

        internal void Rebuild(EntityManager manager, NavMeshData data, Mesh floor)
        {
            vertices.Clear();
            indices.Clear();
            sources.Clear();
            using var walls = manager.CreateEntityQuery(typeof(ArenaWallTriangle));
            using var wallEntities = walls.ToEntityArray(Allocator.Temp);
            foreach (var entity in wallEntities)
            foreach (var triangle in manager.GetBuffer<ArenaWallTriangle>(entity, true))
            {
                int start = vertices.Count;
                vertices.Add(new Vector3(triangle.A.x, 0.2f, triangle.A.y));
                vertices.Add(new Vector3(triangle.B.x, 0.2f, triangle.B.y));
                vertices.Add(new Vector3(triangle.C.x, 0.2f, triangle.C.y));
                bool upward = math.determinant(new float2x2(triangle.B - triangle.A, triangle.C - triangle.A)) < 0;
                indices.Add(start);
                indices.Add(start + (upward ? 1 : 2));
                indices.Add(start + (upward ? 2 : 1));
            }
            obstacles.Clear();
            obstacles.SetVertices(vertices);
            obstacles.SetTriangles(indices, 0);
            obstacles.RecalculateBounds();
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Mesh, sourceObject = floor,
                transform = Matrix4x4.identity, area = 0
            });
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Mesh, sourceObject = obstacles,
                transform = Matrix4x4.identity, area = 1
            });

            using var points = manager.CreateEntityQuery(typeof(SpawnPoint), typeof(Unity.Transforms.LocalTransform));
            using var pointEntities = points.ToEntityArray(Allocator.Temp);
            foreach (var entity in pointEntities)
            {
                var point = manager.GetComponentData<SpawnPoint>(entity);
                if (!ArenaPlacement.IsBuilding(point.Type)) continue;
                Vector3 position = manager.GetComponentData<Unity.Transforms.LocalTransform>(entity).Position;
                int side = ArenaPlacement.Side(point.Type);
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    transform = Matrix4x4.Translate(SmoothNavigationPath.ToNav(ArenaPlacement.Snap(position, side))),
                    size = new Vector3(side, 4, side), area = 1
                });
            }
            var bounds = floor.bounds;
            bounds.Expand(new Vector3(2, 8, 2));
            NavMeshBuilder.UpdateNavMeshData(data, ArenaNavigationSettings.Create(), sources, bounds);
        }

        public void Dispose() => UnityEngine.Object.DestroyImmediate(obstacles);
    }
}
