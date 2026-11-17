using System.IO;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using Unity.Scenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrepareSpawnScene
{
    private const string Folder = "Assets/Game/Arena/Spawning/";
    private const string ScenePath = "Assets/Game/Scenes/WorldObjects.unity";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");
        var main = SceneManager.GetActiveScene();
        if (main.path != "Assets/Game/Scenes/Main.unity")
            throw new System.Exception("Open Main before preparing spawn points.");
        if (File.Exists(ScenePath)) throw new System.Exception("WorldObjects already exists; edit the saved scene instead.");

        Directory.CreateDirectory(Folder + "Prefabs");
        Directory.CreateDirectory(Folder + "Pools");
        AssetDatabase.Refresh();
        var pool = CreatePool();
        var basePoint = CreatePointPrefab("BaseSpawnPoint", WorldObjectType.Building);
        var poiPoint = CreatePointPrefab("StationaryPoiSpawnPoint", WorldObjectType.Building);
        var poolPrefab = CreatePoolPrefab(pool);
        var subScenePrefab = CreateSubScenePrefab();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        PrefabUtility.InstantiatePrefab(poolPrefab, scene);
        AddPoint(scene, basePoint, "LeftBase", -21.5f, 0, 0);
        AddPoint(scene, basePoint, "RightBase", 21.5f, 0, 1);
        AddPoint(scene, poiPoint, "CenterPoi", 0, 0, -1);
        AddPoint(scene, poiPoint, "NorthWestPoi", -10, 10, -1);
        AddPoint(scene, poiPoint, "NorthEastPoi", 10, 10, -1);
        AddPoint(scene, poiPoint, "SouthWestPoi", -10, -10, -1);
        AddPoint(scene, poiPoint, "SouthEastPoi", 10, -10, -1);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.CloseScene(scene, true);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(subScenePrefab, main);
        var subScene = instance.GetComponent<SubScene>();
        subScene.SceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        subScene.AutoLoadScene = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(subScene);
        EditorSceneManager.MarkSceneDirty(main);
        EditorSceneManager.SaveScene(main);
        AssetDatabase.SaveAssets();

        Selection.activeObject = pool;
        return "Saved WorldObjects SubScene with seven prefab spawn points: two owned bases and five neutral stationary POIs. Main auto-loads the scene. DefaultSpawnPool contains one base and all four POIs. No game was started.";
    }

    private static SpawnPrefabPool CreatePool()
    {
        var pool = ScriptableObject.CreateInstance<SpawnPrefabPool>();
        pool.Prefabs = new[]
        {
            "Assets/Game/WorldObjects/PlayerBase/PlayerBase.prefab",
            "Assets/Game/WorldObjects/StationaryPOI/Beacon/Beacon.prefab",
            "Assets/Game/WorldObjects/StationaryPOI/Generator/Generator.prefab",
            "Assets/Game/WorldObjects/StationaryPOI/Reservoir/Reservoir.prefab",
            "Assets/Game/WorldObjects/StationaryPOI/Cannon/Cannon.prefab"
        }.Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
        AssetDatabase.CreateAsset(pool, Folder + "Pools/DefaultSpawnPool.asset");
        return pool;
    }

    private static GameObject CreatePointPrefab(string name, WorldObjectType type)
    {
        var root = new GameObject(name, typeof(SpawnPointAuthoring));
        root.GetComponent<SpawnPointAuthoring>().Type = type;
        root.GetComponent<SpawnPointAuthoring>().Building = name == "BaseSpawnPoint" ? BuildingKind.Base : BuildingKind.None;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreatePoolPrefab(SpawnPrefabPool pool)
    {
        var root = new GameObject("SpawnPool", typeof(SpawnPoolAuthoring));
        root.GetComponent<SpawnPoolAuthoring>().Pool = pool;
        root.GetComponent<SpawnPoolAuthoring>().Config = AssetDatabase.LoadAssetAtPath<StartingSpawnSystemConfig>(
            Folder + "Configuration/StartingSpawnSystemConfig.asset");
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "Prefabs/SpawnPool.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateSubScenePrefab()
    {
        var root = new GameObject("WorldObjects", typeof(SubScene));
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "Prefabs/WorldObjectsSubScene.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void AddPoint(Scene scene, GameObject prefab, string name, float x, float y, int owner)
    {
        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        root.name = name;
        root.transform.position = new Vector3(x, y, 0);
        var point = root.GetComponent<SpawnPointAuthoring>();
        point.Color = (AffiliationColor)owner;
        PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(point);
    }
}
