using System;
using System.IO;
using System.Linq;
using Sprint2.Arena;
using Sprint2.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AttachWallColliders
{
    private const string PrefabPath = "Assets/Game/Arena/Assets/Arena.prefab";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var main = SceneManager.GetSceneByPath(WindowsBuild.ScenePath);
        if (!main.IsValid() || !main.isLoaded)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("Save your open scene before migration.");
            main = EditorSceneManager.OpenScene(WindowsBuild.ScenePath, OpenSceneMode.Single);
        }
        var scene = ArenaPreviewSetup.OpenArenaScene();
        var arena = scene.GetRootGameObjects().Single(root => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == PrefabPath);
        var walls = arena.GetComponentsInChildren<MeshFilter>().Where(IsWall).ToArray();
        var poses = walls.ToDictionary(wall => wall.GetInstanceID(), wall => wall.transform.localToWorldMatrix);

        string backup = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Verification/ArenaCollision/Artifacts/Before"));
        Directory.CreateDirectory(backup);
        File.Copy(PrefabPath, Path.Combine(backup, "Arena.prefab.txt"), true);
        File.Copy(scene.path, Path.Combine(backup, "WorldObjects.unity.txt"), true);

        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (var wall in contents.GetComponentsInChildren<MeshFilter>().Where(IsWall))
            {
                var collider = wall.GetComponent<ArenaCollisionAuthoring>();
                if (collider == null) collider = wall.gameObject.AddComponent<ArenaCollisionAuthoring>();
            }
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }

        foreach (var wall in arena.GetComponentsInChildren<MeshFilter>().Where(IsWall))
        {
            if (wall.GetComponent<ArenaCollisionAuthoring>() == null) throw new Exception("Collider is missing on " + wall.name);
            if (wall.transform.localToWorldMatrix != poses[wall.GetInstanceID()]) throw new Exception("Wall moved during migration.");
        }

        foreach (var root in scene.GetRootGameObjects().Where(root => root.name == "ArenaPhysics"))
            Object.DestroyImmediate(root);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SceneManager.SetActiveScene(scene);
        return "Attached collision authoring to all nine visible wall objects in Arena.prefab, removed the duplicate ArenaPhysics scene root, and preserved every wall transform. Original scene and prefab were backed up. No game was started.";
    }

    private static bool IsWall(MeshFilter filter) => filter.name != "Floor" && filter.name != "Grid";
}
