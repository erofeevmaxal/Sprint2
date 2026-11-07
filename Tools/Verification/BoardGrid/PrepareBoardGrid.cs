using System;
using System.Collections.Generic;
using System.Linq;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Presentation.Arena;
using Sprint2.Presentation.Robots;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PrepareBoardGrid
{
    private const string Game = "Assets/Game/";
    private const string Arena = Game + "Arena/Assets/Arena.prefab";
    private const string Cells = Game + "Arena/Cells/Assets/";
    private const string Colliders = Game + "Arena/Assets/Colliders/";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
        EnsureSceneIsSaved("WorldObjects");
        EnsureSceneIsSaved("Simulation");
        EnsureSceneIsSaved("Main");
        PrepareLayers();

        if (!AssetDatabase.IsValidFolder(Colliders.TrimEnd('/')))
            AssetDatabase.CreateFolder(Game + "Arena/Assets", "Colliders");
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Colliders + "ArenaContact.physicMaterial");
        if (material == null)
        {
            material = new PhysicsMaterial("ArenaContact")
            {
                dynamicFriction = 0,
                staticFriction = 0,
                bounciness = 0,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(material, Colliders + "ArenaContact.physicMaterial");
        }

        EditPrefab(Arena, root =>
        {
            SetDepth(root.transform.Find("Floor"), ArenaRenderOrder.FloorDepth, ArenaRenderOrder.Field, 0);
            SetDepth(root.transform.Find("Grid"), ArenaRenderOrder.GridDepth, ArenaRenderOrder.Field, 1);
            foreach (var wall in root.GetComponentsInChildren<ArenaCollisionAuthoring>())
            {
                ArenaPlacement.SnapInScene(wall.transform, CellCoordinates.BuildingSide, ArenaRenderOrder.WallDepth);
                wall.GetComponent<Renderer>().sortingLayerName = ArenaRenderOrder.Objects;
                var collider = GetOrAdd<MeshCollider>(wall.gameObject);
                collider.sharedMaterial = material;
                collider.providesContacts = true;
                var meshPath = Colliders + wall.name + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null)
                {
                    mesh = Sprint2.Editor.ArenaColliderGeometry.CreateMesh(wall.GetComponent<MeshFilter>().sharedMesh);
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }
                collider.sharedMesh = mesh;
            }
        });

        EditPrefab(Cells + "TerritoryView.prefab", root =>
            SetDepth(root.transform, ArenaRenderOrder.CellDepth, ArenaRenderOrder.Cells, 0));
        EditPrefab(Cells + "PaintedCell.prefab", root =>
        {
            var renderer = root.GetComponent<Renderer>();
            renderer.sortingLayerName = ArenaRenderOrder.Cells;
            renderer.sortingOrder = 0;
        });
        EditPrefab(Game + "Match/Prefabs/RobotBody.prefab", root =>
        {
            var collider = GetOrAdd<SphereCollider>(root);
            collider.radius = 0.55f;
            collider.sharedMaterial = material;
            collider.providesContacts = true;
        });

        foreach (var path in AssetDatabase.GetAllAssetPaths().Where(path => path.StartsWith(Game) && path.EndsWith(".prefab")))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            if (prefab.TryGetComponent<BuildingZoneAuthoring>(out _))
                EditPrefab(path, root => SetZone(root.GetComponent<BuildingZoneAuthoring>()));
            if (path.StartsWith(Game + "Robots/Prefabs/") && prefab.GetComponentInChildren<Renderer>(true) != null)
                EditPrefab(path, root =>
                {
                    SetObjectLayer(root);
                    root.transform.localScale = new Vector3(0.6f, 0.6f, 1);
                });
            if (prefab.TryGetComponent<WorldObjectAuthoring>(out _))
                EditPrefab(path, root => PrepareWorldObject(root, material));
        }

        foreach (var guid in AssetDatabase.FindAssets("t:ArenaZoneConfig", new[] { Game.TrimEnd('/') }))
        {
            var config = AssetDatabase.LoadAssetAtPath<ArenaZoneConfig>(AssetDatabase.GUIDToAssetPath(guid));
            Sprint2.Editor.ZoneBorderMesh.Update(config);
        }

        EditScene("WorldObjects", roots =>
        {
            var arena = roots.Single(root => root.name == "Arena").transform;
            var floor = arena.Find("Floor");
            floor.localPosition = new Vector3(0, 0, ArenaRenderOrder.FloorDepth);
            Record(floor);
            foreach (var point in roots.SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()))
            {
                ArenaPlacement.SnapInScene(point.transform, ArenaPlacement.Side(point.Type));
                Record(point.transform);
                if (point.TryGetComponent<BuildingZoneAuthoring>(out var zone)) SetZone(zone);
            }
            foreach (var wall in roots.SelectMany(root => root.GetComponentsInChildren<ArenaCollisionAuthoring>()))
            {
                ArenaPlacement.SnapInScene(wall.transform, CellCoordinates.BuildingSide, ArenaRenderOrder.WallDepth);
                Record(wall.transform);
            }
        });

        var robotPoses = new Dictionary<(int, int), Pose>();
        EditScene("Main", roots =>
        {
            var view = roots.Single(root => root.GetComponent<ArenaCellsView>() != null).transform;
            view.localPosition = new Vector3(0, 0, ArenaRenderOrder.CellDepth);
            Record(view);
            foreach (var robot in roots.SelectMany(root => root.GetComponentsInChildren<RobotEntityView>()))
            {
                var position = ArenaPlacement.Snap(robot.transform.position, 1);
                robot.transform.position = position;
                Record(robot.transform);
                robotPoses.Add((robot.Player, robot.Slot), new Pose(position, robot.transform.rotation));
            }
        });
        EditScene("Simulation", roots =>
        {
            foreach (var robot in roots.SelectMany(root => root.GetComponentsInChildren<RobotBodyAuthoring>()))
            {
                var pose = robotPoses[(robot.Player, robot.Slot)];
                pose.position.z = 0;
                robot.transform.SetPositionAndRotation(pose.position, pose.rotation);
                Record(robot.transform);
            }
        });
        AssetDatabase.SaveAssets();
        Sprint2.Editor.ArenaNavigationAssets.Rebuild();
        return "Saved grid-aligned scenes, renderer layers, outward zone borders and visible collider components.";
    }

    private static void PrepareWorldObject(GameObject root, PhysicsMaterial material)
    {
        SetObjectLayer(root);
        var authoring = root.GetComponent<WorldObjectAuthoring>();
        if (authoring.Type == WorldObjectType.Module) return;
        Collider collider;
        if (ArenaPlacement.IsBuilding(authoring.Type))
        {
            var box = GetOrAdd<BoxCollider>(root);
            box.size = new Vector3(CellCoordinates.BuildingSide, CellCoordinates.BuildingSide, 2);
            collider = box;
            FitBuildingArt(root);
        }
        else
        {
            if (!root.TryGetComponent<SphereCollider>(out var sphere))
            {
                sphere = root.AddComponent<SphereCollider>();
                sphere.radius = 0.55f;
            }
            collider = sphere;
        }
        collider.sharedMaterial = material;
        collider.providesContacts = true;
    }

    private static void FitBuildingArt(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<SpriteRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        var center = root.transform.position;
        if (bounds.min.x >= center.x - 1 && bounds.max.x <= center.x + 1 &&
            bounds.min.y >= center.y - 1 && bounds.max.y <= center.y + 1) return;

        float scale = Mathf.Min(1, 1.98f / Mathf.Max(bounds.size.x, bounds.size.y));
        var offset = (Vector2)(bounds.center - center);
        foreach (Transform child in root.transform)
        {
            var position = child.localPosition;
            position.x = (position.x - offset.x) * scale;
            position.y = (position.y - offset.y) * scale;
            child.localPosition = position;
            var size = child.localScale;
            child.localScale = new Vector3(size.x * scale, size.y * scale, size.z);
        }
    }

    private static void SetObjectLayer(GameObject root)
    {
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            renderer.sortingLayerName = ArenaRenderOrder.Objects;
    }

    private static void SetZone(BuildingZoneAuthoring zone)
    {
        if (zone.Config == null || zone.Border == null) return;
        var root = zone.transform;
        var position = ArenaPlacement.Snap(root.position, ArenaPlacement.Side(zone.GetComponent<SpawnPointAuthoring>().Type));
        int side = zone.Config.SideCells;
        var minimum = ZoneBounds.Minimum(new Unity.Mathematics.float2(position.x, position.y), side);
        var border = zone.Border.transform;
        border.position = new Vector3(minimum.x + side * 0.5f, minimum.y + side * 0.5f, ArenaRenderOrder.ZoneDepth);
        var renderer = border.GetComponent<Renderer>();
        renderer.sortingLayerName = ArenaRenderOrder.Zones;
        renderer.sortingOrder = 0;
        Record(border);
        Record(renderer);
    }

    private static void SetDepth(Transform transform, float depth, string layer, int order)
    {
        var position = transform.localPosition;
        position.z = depth;
        transform.localPosition = position;
        var renderer = transform.GetComponent<Renderer>();
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
    }

    private static void PrepareLayers()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = settings.FindProperty("m_SortingLayers");
        var names = new[] { ArenaRenderOrder.Field, ArenaRenderOrder.Cells, ArenaRenderOrder.Zones,
            ArenaRenderOrder.Objects, ArenaRenderOrder.RaisedAbilities };
        for (int i = 0; i < names.Length; i++)
        {
            if (SortingLayer.layers.Any(layer => layer.name == names[i])) continue;
            int index = layers.arraySize;
            layers.InsertArrayElementAtIndex(index);
            var layer = layers.GetArrayElementAtIndex(index);
            layer.FindPropertyRelative("name").stringValue = names[i];
            layer.FindPropertyRelative("uniqueID").intValue = 184003500 + i;
            layer.FindPropertyRelative("locked").boolValue = false;
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
        => target.TryGetComponent<T>(out var current) ? current : target.AddComponent<T>();

    private static void EditPrefab(string path, Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target))
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    private static string ScenePath(string name) => Game + "Scenes/" + name + ".unity";

    private static void EnsureSceneIsSaved(string name)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath(name));
        if (scene.IsValid() && scene.isDirty) throw new InvalidOperationException("Save " + name + " before migration.");
    }

    private static void EditScene(string name, Action<GameObject[]> edit)
    {
        string path = ScenePath(name);
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            edit(scene.GetRootGameObjects());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
