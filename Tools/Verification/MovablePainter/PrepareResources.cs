using System;
using System.IO;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Editor;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.MovablePOI;
using Sprint2.WorldObjects.Paint;
using Sprint2.Presentation.Affiliation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PreparePainterResources
{
    private const string Spawn = "Assets/Game/Arena/Spawning/";
    private const string Painter = "Assets/Game/WorldObjects/MovablePOI/Painter/";
    private const string Base = "Assets/Game/WorldObjects/PlayerBase/";
    private const string ScenePath = "Assets/Game/Scenes/WorldObjects.unity";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        Directory.CreateDirectory(Painter);
        Directory.CreateDirectory("../Tools/Verification/MovablePainter/Artifacts");
        if (!File.Exists("../Tools/Verification/MovablePainter/Artifacts/WorldObjects.before.unity"))
            File.Copy(ScenePath, "../Tools/Verification/MovablePainter/Artifacts/WorldObjects.before.unity");
        AssetDatabase.Refresh();

        var paint = Config<PaintSourceConfig>(Base + "PaintSourceConfig.asset");
        var basePrefab = PrefabUtility.LoadPrefabContents(Base + "PlayerBase.prefab");
        try
        {
            var source = basePrefab.GetComponent<PaintSourceAuthoring>() ?? basePrefab.AddComponent<PaintSourceAuthoring>();
            source.Config = paint;
            PrefabUtility.SaveAsPrefabAsset(basePrefab, Base + "PlayerBase.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(basePrefab); }

        var painterConfig = Config<MovablePainterConfig>(Painter + "PainterConfig.asset");
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Painter + "Circle.asset");
        if (mesh == null)
        {
            mesh = new Mesh { name = "PainterCircle" };
            const int segments = 64;
            var vertices = new Vector3[segments + 1];
            var triangles = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.55f;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % segments + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Painter + "Circle.asset");
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>(Painter + "Circle.mat");
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "PainterCircle" };
            material.SetColor("_BaseColor", Color.gray);
            AssetDatabase.CreateAsset(material, Painter + "Circle.mat");
        }
        var root = new GameObject("Painter", typeof(MeshFilter), typeof(MeshRenderer), typeof(WorldObjectAuthoring),
            typeof(MovablePainterAuthoring), typeof(ColorMaterialAuthoring));
        root.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = root.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var definition = root.GetComponent<WorldObjectAuthoring>();
        definition.Type = WorldObjectType.MovablePoi;
        definition.Color = AffiliationColor.Neutral;
        var collider = root.AddComponent<SphereCollider>();
        collider.radius = 0.55f;
        collider.providesContacts = true;
        root.GetComponent<MovablePainterAuthoring>().Config = painterConfig;
        float multiplier = AssetDatabase.LoadAssetAtPath<StartingSpawnSystemConfig>(Spawn + "Configuration/StartingSpawnSystemConfig.asset").SizeMultiplier;
        root.transform.localScale = Vector3.one / multiplier;
        var painterPrefab = PrefabUtility.SaveAsPrefabAsset(root, Painter + "Painter.prefab");
        Object.DestroyImmediate(root);

        var stationary = Config<SpawnPrefabPool>(Spawn + "Pools/StationaryPoiPool.asset");
        stationary.Prefabs = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>(Spawn + "Pools/DefaultSpawnPool.asset").Prefabs
            .Where(item => item.GetComponent<WorldObjectAuthoring>().Type == WorldObjectType.StationaryPoi).ToArray();
        var movable = Config<SpawnPrefabPool>(Spawn + "Pools/MovablePoiPool.asset");
        movable.Prefabs = new[] { painterPrefab };
        EditorUtility.SetDirty(stationary);
        EditorUtility.SetDirty(movable);

        string commonPath = Spawn + "Prefabs/PoiSpawnPoint.prefab";
        var common = AssetDatabase.LoadAssetAtPath<GameObject>(commonPath);
        if (common == null)
        {
            root = new GameObject("PoiSpawnPoint", typeof(SpawnPointAuthoring));
            common = PrefabUtility.SaveAsPrefabAsset(root, commonPath);
            Object.DestroyImmediate(root);
        }
        // Existing stationary instances retain their root and component identifiers.
        // Convert their prefab to a variant of the common point in place.
        string stationaryPath = Spawn + "Prefabs/StationaryPoiSpawnPoint.prefab";
        var oldStationary = PrefabUtility.LoadPrefabContents(stationaryPath);
        var zoneConfig = oldStationary.GetComponent<BuildingZoneAuthoring>().Config;
        PrefabUtility.UnloadPrefabContents(oldStationary);
        var stationaryRoot = (GameObject)PrefabUtility.InstantiatePrefab(common);
        stationaryRoot.name = "StationaryPoiSpawnPoint";
        var point = stationaryRoot.GetComponent<SpawnPointAuthoring>();
        point.Type = WorldObjectType.StationaryPoi;
        point.Pool = stationary;
        point.Probability = 1;
        AddZone(stationaryRoot, zoneConfig);
        PrefabUtility.SaveAsPrefabAsset(stationaryRoot, stationaryPath);
        Object.DestroyImmediate(stationaryRoot);

        var movableRoot = (GameObject)PrefabUtility.InstantiatePrefab(common);
        movableRoot.name = "MovablePoiSpawnPoint";
        point = movableRoot.GetComponent<SpawnPointAuthoring>();
        point.Type = WorldObjectType.MovablePoi;
        point.Pool = movable;
        point.Probability = 0.5f;
        var movablePoint = PrefabUtility.SaveAsPrefabAsset(movableRoot, Spawn + "Prefabs/MovablePoiSpawnPoint.prefab");
        Object.DestroyImmediate(movableRoot);

        var baseZone = Config<ArenaZoneConfig>(Base + "BaseZoneConfig.asset");
        baseZone.SideCells = zoneConfig.SideCells;
        baseZone.BorderWidth = zoneConfig.BorderWidth;
        baseZone.AlwaysOwnColor = true;
        if (baseZone.BorderMesh == null)
        {
            baseZone.BorderMesh = new Mesh { name = "BaseZoneBorder" };
            AssetDatabase.CreateAsset(baseZone.BorderMesh, Base + "BaseZoneBorder.asset");
        }
        ZoneBorderMesh.Update(baseZone);
        EditorUtility.SetDirty(baseZone);
        var basePoint = PrefabUtility.LoadPrefabContents(Spawn + "Prefabs/BaseSpawnPoint.prefab");
        AddZone(basePoint, baseZone);
        PrefabUtility.SaveAsPrefabAsset(basePoint, Spawn + "Prefabs/BaseSpawnPoint.prefab");
        PrefabUtility.UnloadPrefabContents(basePoint);

        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool loaded = scene.IsValid() && scene.isLoaded;
        if (!loaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        var points = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
        int next = 10;
        foreach (var item in points.OrderBy(item => item.name))
        {
            item.ObjectId = item.Type == WorldObjectType.PlayerBase ? (item.transform.position.x < 0 ? 1 : 2) : next++;
            item.Probability = item.Type == WorldObjectType.MovablePoi ? 0.5f : 1;
            if (item.Type == WorldObjectType.StationaryPoi) item.Pool = stationary;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }
        foreach (var home in points.Where(item => item.Type == WorldObjectType.PlayerBase))
        {
            float side = home.transform.position.x < 0 ? -1 : 1;
            Vector3[] offsets = { new Vector3(-side * 2, 2.3f), new Vector3(-side * 3, 6), new Vector3(-side * 3, -6) };
            for (int i = 0; i < offsets.Length; i++)
            {
                string name = (side < 0 ? "Left" : "Right") + "MovablePoi" + (i + 1);
                var existing = scene.GetRootGameObjects().FirstOrDefault(item => item.name == name);
                var instance = existing ?? (GameObject)PrefabUtility.InstantiatePrefab(movablePoint, scene);
                instance.name = name;
                instance.transform.position = home.transform.position + offsets[i];
                var spawnPoint = instance.GetComponent<SpawnPointAuthoring>();
                spawnPoint.ObjectId = (side < 0 ? 101 : 201) + i;
                spawnPoint.Color = AffiliationColor.Neutral;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(spawnPoint);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!loaded) EditorSceneManager.CloseScene(scene, true);
        AssetDatabase.SaveAssets();
        return "Saved painter, source/zone configs, common spawn-point variants, independent pools and six 50% points (one per base inside its zone).";
    }

    private static T Config<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static BuildingZoneAuthoring AddZone(GameObject root, ArenaZoneConfig config)
    {
        var zone = root.GetComponent<BuildingZoneAuthoring>() ?? root.AddComponent<BuildingZoneAuthoring>();
        zone.Config = config;
        var border = root.transform.Find("ZoneBorder");
        if (border == null)
        {
            border = new GameObject("ZoneBorder", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            border.SetParent(root.transform, false);
        }
        zone.Border = border.GetComponent<MeshFilter>();
        zone.Border.sharedMesh = config.BorderMesh;
        var renderer = border.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Arena/Zones/Configuration/ZoneBorder.mat");
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return zone;
    }
}
