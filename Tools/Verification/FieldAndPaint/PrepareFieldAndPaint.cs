using System;
using System.Linq;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PrepareFieldAndPaint
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
        var sceneNames = new[] { "Main", "Simulation", "WorldObjects" };
        foreach (var name in sceneNames)
        {
            var scene = SceneManager.GetSceneByPath(ScenePath(name));
            if (scene.IsValid() && scene.isDirty) throw new InvalidOperationException("Save " + name + " first.");
        }

        int blue = 0, red = 0, sources = 0, bases = 0, bars = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            bool cells = path.EndsWith("/ArenaCells.prefab");
            if (!cells && NamedComponents(asset, "PaintSourceAuthoring").Length == 0 &&
                asset.GetComponentsInChildren<RobotBodyAuthoring>(true).Length == 0) continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (cells)
                foreach (var cell in root.GetComponentsInChildren<ArenaCellAuthoring>(true))
                {
                    cell.InitialOwner = cell.Coordinate.x < 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
                    if (cell.InitialOwner == TerritoryOwner.Blue) blue++; else red++;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(cell);
                }

                foreach (var source in NamedComponents(root, "PaintSourceAuthoring"))
                {
                    Object.DestroyImmediate(source);
                    sources++;
                }

                foreach (var robot in root.GetComponentsInChildren<RobotBodyAuthoring>(true))
                    robot.PaintRefillPerSecond = 5;

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        foreach (var guid in AssetDatabase.FindAssets("t:SpawnPrefabPool", new[] { "Assets/Game" }))
        {
            var pool = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>(AssetDatabase.GUIDToAssetPath(guid));
            var prefabs = pool.Prefabs.Where(prefab => prefab == null ||
                prefab.GetComponent<WorldObjectAuthoring>().Building != BuildingKind.Base).ToArray();
            if (prefabs.Length == pool.Prefabs.Length) continue;
            pool.Prefabs = prefabs;
            EditorUtility.SetDirty(pool);
        }

        foreach (var name in sceneNames)
        {
            var scene = SceneManager.GetSceneByPath(ScenePath(name));
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath(name), OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                foreach (var cell in roots.SelectMany(root => root.GetComponentsInChildren<ArenaCellAuthoring>(true)))
                {
                    var property = new SerializedObject(cell).FindProperty("InitialOwner");
                    if (property.prefabOverride) PrefabUtility.RevertPropertyOverride(property, InteractionMode.AutomatedAction);
                }

                foreach (var point in roots.SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>(true)).ToArray())
                {
                    if (point.Building != BuildingKind.Base) continue;
                    Object.DestroyImmediate(point.gameObject);
                    bases++;
                }

                foreach (var bar in roots.Where(root => root != null)
                             .SelectMany(root => NamedComponents(root, "PaintBarView")).ToArray())
                {
                    Object.DestroyImmediate(bar.gameObject);
                    bars++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        AssetDatabase.SaveAssets();
        return $"Blue cells: {blue}; red cells: {red}; removed source components: {sources}; base points: {bases}; source bars: {bars}. Robot paint hover retained; refill: 5/s.";
    }

    private static string ScenePath(string name) => "Assets/Game/Scenes/" + name + ".unity";

    private static MonoBehaviour[] NamedComponents(GameObject root, string name)
        => root.GetComponentsInChildren<MonoBehaviour>(true)
            .Where(component => component != null && component.GetType().Name == name).ToArray();

    public static string RebuildNavigation()
    {
        Sprint2.Editor.ArenaNavigationAssets.Rebuild();
        return "Rebuilt navigation after removing bases; ordinary robot navigation retained.";
    }
}
