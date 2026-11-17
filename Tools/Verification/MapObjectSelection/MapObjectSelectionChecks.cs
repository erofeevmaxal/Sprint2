using System;
using System.Collections.Generic;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Programming;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Expressions;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MapObjectSelectionChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");

        var scene = EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/WorldObjects.unity");
        var previousWorld = World.DefaultGameObjectInjectionWorld;
        using var world = new World("Map object selection verification");
        try
        {
            World.DefaultGameObjectInjectionWorld = world;
            var manager = world.EntityManager;
            var ids = new HashSet<int>();
            var points = new List<SpawnPointAuthoring>();
            foreach (var root in scene.GetRootGameObjects())
                points.AddRange(root.GetComponentsInChildren<SpawnPointAuthoring>(true));

            foreach (var point in points)
            {
                if (point.ObjectId == 0 || !ids.Add(point.ObjectId))
                    throw new Exception($"Duplicate or missing object ID: {point.ObjectId} ({point.name}).");
                var entity = manager.CreateEntity(typeof(ObjectReferenceId), typeof(LocalTransform), typeof(ColorAffiliation), typeof(WorldObject));
                manager.SetComponentData(entity, new ObjectReferenceId { Value = point.ObjectId });
                manager.SetComponentData(entity, LocalTransform.FromPosition(point.transform.position));
                manager.SetComponentData(entity, new WorldObject { Type = point.Type });
            }

            var type = typeof(ProgrammingMenu).Assembly.GetType("Sprint2.Programming.MapObjectTargets");
            var targets = Activator.CreateInstance(type, true);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            type.GetMethod("Refresh", flags).Invoke(targets, null);
            var find = type.GetMethod("Find", flags);
            var context = new ObjectProgramContext(manager, Entity.Null, new ProgramExecution());
            int upgrades = 0;
            foreach (var point in points)
            {
                if (point.Type != WorldObjectType.Module) continue;
                var position = point.transform.position;
                int selected = (int)find.Invoke(targets, new object[] { new Vector2(position.x, position.y) });
                if (selected != point.ObjectId) throw new Exception($"Map selected {selected} instead of {point.ObjectId}.");
                var resolved = context.Resolve(new ObjectExpression("selected", ObjectQuery.Reference, selected));
                if (resolved == Entity.Null || Vector3.Distance(manager.GetComponentData<LocalTransform>(resolved).Position, position) > 0.001f)
                    throw new Exception($"Selected upgrade {selected} resolved to another position.");
                if (point.name == "ModuleSpawn08 (1)" && point.ObjectId != 307)
                    throw new Exception("Existing left upgrade reference 307 changed.");
                upgrades++;
            }
            return $"PASS: {points.Count} spawn IDs are unique; map selection and program resolution agree for all {upgrades} upgrades. No Play Mode.";
        }
        finally
        {
            World.DefaultGameObjectInjectionWorld = previousWorld;
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
