using System;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class CheckSpawnDirection
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only");
        int checkedCount = 0;
        foreach (string name in new[] { "Generator", "Reservoir", "Beacon", "Cannon", "PlayerBase" })
        {
            string folder = name == "PlayerBase" ? "PlayerBase/" : "StationaryPOI/" + name + "/";
            var root = PrefabUtility.LoadPrefabContents("Assets/Game/WorldObjects/" + folder + name + ".prefab");
            try
            {
                using var store = new BlobAssetStore(128);
                using var world = new World("Spawn direction check", WorldFlags.Conversion);
                var assembly = typeof(Baker<>).Assembly;
                var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
                var settings = Activator.CreateInstance(settingsType);
                settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
                assembly.GetType("Unity.Entities.BakingUtility", true)
                    .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { world, new[] { root }, settings });
                var manager = world.EntityManager;
                using var query = manager.CreateEntityQuery(typeof(WorldObject));
                var prefab = query.GetSingletonEntity();
                var definition = manager.GetComponentData<WorldObject>(prefab);
                if (definition.HasDirection != (name == "Cannon")) throw new Exception(name + ": wrong baked flag");
                manager.AddComponent<Prefab>(prefab);
                var prefabPose = manager.GetComponentData<LocalTransform>(prefab);
                prefabPose.Rotation = quaternion.RotateZ(.2f);
                manager.SetComponentData(prefab, prefabPose);
                var config = manager.CreateEntity(typeof(StartingSpawnSettings));
                manager.SetComponentData(config, new StartingSpawnSettings { SizeMultiplier = 1 });
                manager.AddBuffer<SpawnPoolEntry>(config).Add(new SpawnPoolEntry { Type = definition.Type, Prefab = prefab });
                var spawner = world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>();
                foreach (float x in new[] { -3f, 0f, 3f })
                foreach (float y in new[] { -4f, 4f })
                {
                    var point = manager.CreateEntity(typeof(SpawnPoint), typeof(LocalTransform));
                    manager.SetComponentData(point, new SpawnPoint { Type = definition.Type, Color = AffiliationColor.Blue });
                    var position = new float3(x, y, 0);
                    manager.SetComponentData(point, LocalTransform.FromPositionRotation(position, quaternion.RotateZ(1.1f)));
                    spawner.Update();
                    var spawned = manager.GetComponentData<SpawnPoint>(point).SpawnedEntity;
                    var actual = manager.GetComponentData<LocalTransform>(spawned);
                    var expected = definition.HasDirection ? SpawnOrientation.FaceCenter(position) : prefabPose.Rotation;
                    if (math.abs(math.dot(actual.Rotation.value, expected.value)) < .9999f)
                        throw new Exception(name + ": wrong rotation at " + position);
                    if (!math.all(actual.Position == position)) throw new Exception("Wrong position");
                    spawner.Update();
                    if (manager.GetComponentData<SpawnPoint>(point).SpawnedEntity != spawned)
                        throw new Exception("Repeated spawn");
                    checkedCount++;
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return "PASS: baked five prefabs; " + checkedCount + " spawn cases, Cannon faces center, others keep prefab rotation regardless of point rotation. No Play Mode.";
    }
}
