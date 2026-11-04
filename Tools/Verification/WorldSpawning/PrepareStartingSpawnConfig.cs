using Sprint2.Arena.Spawning;
using UnityEditor;
using UnityEngine;

public static class PrepareStartingSpawnConfig
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");
        const string configPath = "Assets/Game/Arena/Spawning/Configuration/StartingSpawnSystemConfig.asset";
        const string prefabPath = "Assets/Game/Arena/Spawning/Prefabs/SpawnPool.prefab";

        var config = AssetDatabase.LoadAssetAtPath<StartingSpawnSystemConfig>(configPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<StartingSpawnSystemConfig>();
            AssetDatabase.CreateAsset(config, configPath);
        }

        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.GetComponent<SpawnPoolAuthoring>().Config = config;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { Object.DestroyImmediate(root); }

        AssetDatabase.SaveAssets();
        Selection.activeObject = config;
        return "Saved StartingSpawnSystemConfig and assigned it to SpawnPool.prefab. SizeMultiplier defaults to 1.";
    }
}
