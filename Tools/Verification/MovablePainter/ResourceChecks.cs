using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.MovablePOI;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Sprint2.Robots.Navigation;
using Sprint2.Programming;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class PainterResourceChecks
{
    public static object Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        const string scenePath = "Assets/Game/Scenes/WorldObjects.unity";
        var scene = SceneManager.GetSceneByPath(scenePath);
        bool loaded = scene.IsValid() && scene.isLoaded;
        if (!loaded) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var points = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
            Check(points.Count(point => point.Type != WorldObjectType.Module) == 13, "Existing spawn points were lost.");
            Check(points.Select(point => point.ObjectId).Distinct().Count() == points.Length, "Stable IDs are duplicated.");
            var homes = points.Where(point => point.Type == WorldObjectType.PlayerBase).ToArray();
            Check(homes.Length == 2, "Expected two bases.");
            Check(points.Count(point => point.Type == WorldObjectType.StationaryPoi) == 5, "Existing stationary points were lost.");
            Check(points.Where(point => point.Type == WorldObjectType.StationaryPoi).Select(point => point.name).Distinct().Count() == 5,
                "Stationary prefab conversion lost scene names.");
            Check(points.Count(point => point.Type == WorldObjectType.StationaryPoi && point.transform.position.sqrMagnitude < 1) == 1,
                "Stationary prefab conversion lost scene positions.");
            var movable = points.Where(point => point.Type == WorldObjectType.MovablePoi).ToArray();
            Check(movable.Length == 6 && movable.All(point => point.Probability == 0.5f && point.Pool != null), "Movable pool/chance mismatch.");
            foreach (var home in homes)
            {
                var zone = home.GetComponent<BuildingZoneAuthoring>();
                Check(zone != null && zone.Config.AlwaysOwnColor && !zone.SnapToGrid, "Base permanent zone missing.");
                Check(Mathf.Abs(home.transform.position.x) == 21.5f && home.transform.position.y == 0, "Base position changed.");
                var minimum = ZoneBounds.Minimum(new Unity.Mathematics.float2(home.transform.position.x, home.transform.position.y), zone.Config.SideCells);
                var nearby = movable.Where(point => Mathf.Sign(point.transform.position.x) == Mathf.Sign(home.transform.position.x)).ToArray();
                Check(nearby.Length == 3, "Expected three points by each base.");
                Check(nearby.Count(point => ZoneBounds.Contains(minimum, zone.Config.SideCells,
                    new Unity.Mathematics.int2(Mathf.FloorToInt(point.transform.position.x), Mathf.FloorToInt(point.transform.position.y)))) == 1,
                    "Expected exactly one movable point inside each base zone.");
            }
            var common = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Spawning/Prefabs/PoiSpawnPoint.prefab");
            foreach (string name in new[] { "StationaryPoiSpawnPoint", "MovablePoiSpawnPoint" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Spawning/Prefabs/" + name + ".prefab");
                Check(PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Variant, name + " must be a variant.");
                Check(PrefabUtility.GetCorrespondingObjectFromSource(prefab) == common, "Variants must share one source.");
            }

            using var store = new BlobAssetStore(128);
            using var world = new World("Painter resource baking", WorldFlags.Conversion);
            Bake(world, scene, store);
            var manager = world.EntityManager;
            using var pointQuery = manager.CreateEntityQuery(typeof(SpawnPoint));
            Check(pointQuery.CalculateEntityCount() == points.Length, "Baking lost spawn points.");
            using var entities = pointQuery.ToEntityArray(Allocator.Temp);
            // Deterministically exercise both outcomes; never run the game or physics.
            foreach (var entity in entities)
            {
                var point = manager.GetComponentData<SpawnPoint>(entity);
                if (point.Type == WorldObjectType.MovablePoi)
                    point.Probability = point.ObjectId % 2 == 0 ? 0 : 1;
                manager.SetComponentData(entity, point);
            }
            var spawn = world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>();
            spawn.Update();
            int spawned = 0;
            foreach (var entity in entities)
            {
                var point = manager.GetComponentData<SpawnPoint>(entity);
                Check(point.Attempted, "Spawn point was not marked as attempted.");
                bool expected = point.Type != WorldObjectType.MovablePoi || point.Probability == 1;
                Check((point.SpawnedEntity != Entity.Null) == expected, "Spawn chance produced wrong outcome.");
                if (!expected) continue;
                spawned++;
                Check(manager.GetComponentData<ObjectReferenceId>(point.SpawnedEntity).Value == point.ObjectId, "Reference ID was lost.");
                if (point.Type == WorldObjectType.PlayerBase) Check(manager.HasComponent<PaintSource>(point.SpawnedEntity), "Base has no paint.");
                if (point.Type == WorldObjectType.MovablePoi)
                {
                    Check(manager.HasComponent<MovablePainter>(point.SpawnedEntity), "Painter missing.");
                    Check(manager.HasComponent<PhysicsMass>(point.SpawnedEntity) && manager.HasComponent<PhysicsVelocity>(point.SpawnedEntity), "Painter is not dynamic.");
                    Check(Mathf.Abs(manager.GetComponentData<LocalTransform>(point.SpawnedEntity).Scale - 1) < 0.001f, "Painter must match robot size.");
                }
            }
            spawn.Update();
            using var objects = manager.CreateEntityQuery(typeof(WorldObject));
            Check(objects.CalculateEntityCount() == spawned, "Spawn rerolled or duplicated.");
            world.GetOrCreateSystemManaged<PermanentZoneColorSystem>().Update();

            var main = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
            Check(main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Sprint2.Presentation.Paint.PaintBarView>(true)).Count() == 2, "Paint bars missing.");
            Check(main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MapObjectPicker>(true)).Count() == 1, "Map picker missing.");
            Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Programming/Blocks/Prefabs/Block_unit_map_object.prefab").GetComponentInChildren<MapObjectFieldView>(true) != null, "Map field view missing.");
            foreach (var view in AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Programming/Blocks/Prefabs/Block_unit_map_object.prefab").GetComponentsInChildren<UBlockly.UGUI.BaseView>(true))
                Check(view.Childs.All(child => child != null), "Map block contains a broken field-view reference.");
            return new { status = "PASS", spawned, points = points.Select(point => new { point.name, point.ObjectId, position = point.transform.position.ToString(), point.Probability }).ToArray() };
        }
        finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
    }

    private static void Bake(World world, Scene scene, BlobAssetStore store)
    {
        var assembly = typeof(Baker<>).Assembly;
        var type = assembly.GetType("Unity.Entities.BakingSettings", true);
        var settings = Activator.CreateInstance(type);
        type.GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
    }

    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}
