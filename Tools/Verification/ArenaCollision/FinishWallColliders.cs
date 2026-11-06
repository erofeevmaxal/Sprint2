using System;
using System.IO;
using System.Linq;
using Sprint2.Arena;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FinishWallColliders
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        const string prefabPath = "Assets/Game/Arena/Assets/Arena.prefab";
        const string legacyFolder = "Assets/Game/Arena/Assets/Collision";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            if (root.GetComponentsInChildren<ArenaCollisionAuthoring>().Length != 9)
                throw new Exception("Expected nine colliders on the visible walls.");
            // Drop the old serialized Mesh field; geometry now comes from MeshFilter.
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        if (scene.IsValid() && scene.isLoaded)
        {
            if (scene.GetRootGameObjects().Any(value => value.name == "ArenaPhysics"))
                throw new Exception("Duplicate physics scene root still exists.");
            EditorSceneManager.SaveScene(scene);
        }

        var otherAssets = AssetDatabase.GetAllAssetPaths().Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)
            && !path.StartsWith(legacyFolder + "/", StringComparison.Ordinal)
            && (path.EndsWith(".prefab") || path.EndsWith(".unity") || path.EndsWith(".asset"))).ToArray();
        var dependencies = AssetDatabase.GetDependencies(otherAssets, true);
        if (dependencies.Any(path => path.StartsWith(legacyFolder + "/", StringComparison.Ordinal)))
            throw new Exception("Old collision assets are still referenced; they were not deleted.");

        string absoluteLegacy = Path.GetFullPath(legacyFolder);
        string assetsRoot = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
        if (!absoluteLegacy.StartsWith(assetsRoot, StringComparison.OrdinalIgnoreCase))
            throw new Exception("Legacy collision folder is outside project Assets.");
        if (AssetDatabase.IsValidFolder(legacyFolder))
        {
            string backup = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Verification/ArenaCollision/Artifacts/LegacyAssets"));
            Directory.CreateDirectory(backup);
            foreach (string file in Directory.GetFiles(absoluteLegacy))
                File.Copy(file, Path.Combine(backup, Path.GetFileName(file)), true);
            if (File.Exists(absoluteLegacy + ".meta"))
                File.Copy(absoluteLegacy + ".meta", Path.Combine(backup, "Collision.meta"), true);
            if (!AssetDatabase.DeleteAsset(legacyFolder)) throw new Exception("Unity could not remove obsolete collision assets.");
        }
        AssetDatabase.SaveAssets();
        SceneView.RepaintAll();
        return "Saved colliders on Arena walls, removed old separate collider assets after checking all scene/prefab/asset dependencies, and preserved a backup in Artifacts. No game was started.";
    }
}
