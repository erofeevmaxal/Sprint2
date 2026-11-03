using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ArenaColliderChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var root = PrefabUtility.LoadPrefabContents("Assets/Game/Arena/Assets/Arena.prefab");
        Mesh changedMesh = null;
        try
        {
            var walls = root.GetComponentsInChildren<MeshFilter>().Where(wall => wall.name != "Floor" && wall.name != "Grid").ToArray();
            Check(walls.Length == 9 && walls.All(wall => wall.GetComponent<ArenaCollisionAuthoring>() != null
                && wall.GetComponent<MeshRenderer>() != null), "Each wall must own its rendering and collision authoring.");
            Check(root.transform.Find("Floor").GetComponent<ArenaCollisionAuthoring>() == null
                && root.transform.Find("Grid").GetComponent<ArenaCollisionAuthoring>() == null, "Floor/grid must not block movement.");
            BakeAndCheck(root, walls);

            var target = walls.Single(wall => wall.name == "NorthWest");
            target.transform.localPosition += new Vector3(3.25f, -1.5f, 0);
            target.transform.localRotation = Quaternion.Euler(0, 0, 23);
            target.transform.localScale = new Vector3(1.3f, 0.75f, 1.1f);
            root.transform.SetPositionAndRotation(new Vector3(2, -1, 0), Quaternion.Euler(0, 0, -12));
            root.transform.localScale = new Vector3(0.8f, 1.1f, 1);
            BakeAndCheck(root, walls);

            changedMesh = Object.Instantiate(target.sharedMesh);
            var points = changedMesh.vertices;
            for (int i = 0; i < points.Length; i++) points[i].x *= 0.6f;
            changedMesh.vertices = points;
            changedMesh.RecalculateBounds();
            target.sharedMesh = changedMesh;
            BakeAndCheck(root, walls);

            return "PASS: all nine walls render and collide on the same entity. Collider bounds match visible geometry before/after movement, rotation, nonuniform scale, parent transforms and edits to the source mesh. Floor/grid remain nonblocking. Only temporary prefab contents and isolated baking worlds were changed; no game or physics loop ran.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            if (changedMesh != null) Object.DestroyImmediate(changedMesh);
        }
    }

    private static void BakeAndCheck(GameObject root, MeshFilter[] walls)
    {
        using var store = new BlobAssetStore(128);
        using var world = new World("Edit-mode wall collision alignment", WorldFlags.Conversion);
        var assembly = typeof(Baker<>).Assembly;
        var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
        var settings = Activator.CreateInstance(settingsType);
        settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true)
            .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, new[] { root }, settings });

        var manager = world.EntityManager;
        using var query = manager.CreateEntityQuery(typeof(PhysicsCollider), typeof(MaterialMeshInfo), typeof(LocalToWorld));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Check(entities.Length == 9, "Wall rendering and physics were split into different entities.");
        foreach (var wall in walls)
        {
            Entity entity = Entity.Null;
            foreach (var candidate in entities)
                if (manager.GetName(candidate) == wall.name) entity = candidate;
            Check(entity != Entity.Null, "Missing baked wall " + wall.name);
            Check(!manager.HasComponent<Parent>(entity) && !manager.HasComponent<PhysicsVelocity>(entity),
                "Static wall must use its own world-space rigid pose.");

            var pose = manager.GetComponentData<LocalTransform>(entity);
            var collider = manager.GetComponentData<PhysicsCollider>(entity);
            var bounds = collider.Value.Value.CalculateAabb(new RigidTransform(pose.Rotation, pose.Position), pose.Scale);
            var expectedMin = new float2(float.PositiveInfinity);
            var expectedMax = new float2(float.NegativeInfinity);
            foreach (var vertex in wall.sharedMesh.vertices)
            {
                float3 point = wall.transform.TransformPoint(vertex);
                expectedMin = math.min(expectedMin, point.xy);
                expectedMax = math.max(expectedMax, point.xy);

                // Extreme source vertices lie on the outline, unlike triangulation centers.
                var localBounds = wall.sharedMesh.bounds;
                if (Mathf.Abs(vertex.x - localBounds.min.x) > 0.0001f && Mathf.Abs(vertex.x - localBounds.max.x) > 0.0001f
                    && Mathf.Abs(vertex.y - localBounds.min.y) > 0.0001f && Mathf.Abs(vertex.y - localBounds.max.y) > 0.0001f)
                    continue;
                var bodyPoint = math.transform(math.inverse(new RigidTransform(pose.Rotation, pose.Position)), point) / pose.Scale;
                Check(collider.Value.Value.CalculateDistance(new PointDistanceInput
                {
                    Position = bodyPoint,
                    MaxDistance = 0.003f,
                    Filter = CollisionFilter.Default
                }, out DistanceHit hit) && math.abs(hit.Distance) < 0.003f,
                    "Collider surface did not follow visible outline: " + wall.name);
            }
            // Mesh collider bounds are conservative after rotation, so check enclosure,
            // and use the surface-distance queries above to check the actual shape.
            Check(math.all(bounds.Min.xy <= expectedMin + 0.002f) && math.all(bounds.Max.xy >= expectedMax - 0.002f),
                "Collider bounds exclude the visible mesh: " + wall.name);
            Check(bounds.Min.z < 0 && bounds.Max.z > 0, "Collider does not intersect the robot plane.");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
