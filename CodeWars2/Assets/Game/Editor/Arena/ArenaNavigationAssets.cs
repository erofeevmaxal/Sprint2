using System.Collections.Generic;
using System.Linq;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class ArenaNavigationAssets
    {
        private const string ScenePath = "Assets/Game/Scenes/WorldObjects.unity";
        private const string AssetPath = "Assets/Game/Robots/Navigation/Assets/ArenaNavigation.asset";

        [MenuItem("Sprint2/Rebuild Arena Navigation")]
        public static void Rebuild()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var arena = roots.Single(root => root.name == "Arena");
                var floor = arena.transform.Find("Floor").GetComponent<MeshFilter>();
                var walls = roots.SelectMany(root => root.GetComponentsInChildren<MeshFilter>())
                    .Where(filter => filter.GetComponent<ArenaCollisionAuthoring>() != null || filter.GetComponent<WallAuthoring>() != null).ToArray();
                var points = roots.SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>());
                Rebuild(floor, walls, points);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void Rebuild(MeshFilter floor, MeshFilter[] walls, IEnumerable<SpawnPointAuthoring> points)
        {
            var sources = new List<NavMeshBuildSource>();
            var temporaryMeshes = new List<Mesh>();
            try
            {
                AddMesh(floor, 0, 0, sources, temporaryMeshes);
                SaveFloor(temporaryMeshes[0]);
                foreach (var wall in walls)
                    AddMesh(wall, 0.2f, 1, sources, temporaryMeshes);

                foreach (var point in points)
                {
                    if (!ArenaPlacement.IsBuilding(point.Type)) continue;
                    int side = ArenaPlacement.Side(point.Type);
                    var position = ArenaPlacement.Snap(point.transform.position, side);
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.ModifierBox,
                        transform = Matrix4x4.Translate(SmoothNavigationPath.ToNav(position)),
                        size = new Vector3(side, 4, side),
                        area = 1
                    });
                }

                var settings = ArenaNavigationSettings.Create();

                var floorBounds = floor.GetComponent<MeshRenderer>().bounds;
                var bounds = new Bounds(SmoothNavigationPath.ToNav(floorBounds.center),
                    new Vector3(floorBounds.size.x + 2, 8, floorBounds.size.y + 2));
                var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (data == null) throw new System.InvalidOperationException("Could not bake arena navigation.");

                var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(AssetPath);
                data.name = existing.name;
                EditorUtility.CopySerialized(data, existing);
                Object.DestroyImmediate(data);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
            }
            finally
            {
                foreach (var mesh in temporaryMeshes) Object.DestroyImmediate(mesh);
            }
        }

        private static void SaveFloor(Mesh mesh)
        {
            const string path = "Assets/Game/Robots/Navigation/Assets/ArenaFloor.asset";
            const string prefabPath = "Assets/Game/Robots/Navigation/Assets/ArenaNavigation.prefab";
            var floor = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (floor == null)
            {
                floor = Object.Instantiate(mesh);
                floor.name = "ArenaFloor";
                AssetDatabase.CreateAsset(floor, path);
            }
            else
            {
                EditorUtility.CopySerialized(mesh, floor);
                EditorUtility.SetDirty(floor);
                AssetDatabase.SaveAssetIfDirty(floor);
            }
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                prefab.GetComponent<ArenaNavigationAuthoring>().Floor = floor;
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        private static void AddMesh(MeshFilter filter, float height, int area,
            List<NavMeshBuildSource> sources, List<Mesh> temporaryMeshes)
        {
            var vertices = filter.sharedMesh.vertices.Select(vertex =>
            {
                var world = filter.transform.TransformPoint(vertex);
                return new Vector3(world.x, height, world.y);
            }).ToArray();
            var triangles = filter.sharedMesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
                if (Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]],
                    vertices[triangles[i + 2]] - vertices[triangles[i]]).y < 0)
                    (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);

            var mesh = new Mesh { vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            temporaryMeshes.Add(mesh);
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Mesh,
                sourceObject = mesh,
                transform = Matrix4x4.identity,
                area = area
            });
        }
    }
}
