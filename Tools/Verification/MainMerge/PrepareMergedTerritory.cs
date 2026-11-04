using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class PrepareMergedTerritory
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");
        const string mainPath = "Assets/Game/Scenes/Main.unity";
        var main = SceneManager.GetSceneByPath(mainPath);
        if (!main.IsValid() || !main.isLoaded) main = EditorSceneManager.OpenScene(mainPath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(main);
        var prefab = Sprint2.Editor.TerritoryViewAssets.Prepare(out var cells);
        Sprint2.Editor.TerritoryViewAssets.InstallInMain(prefab);
        AssetDatabase.SaveAssets();
        return $"Installed territory presentation for {cells.Length} cells in Main; ECS cell data and WorldObjects were preserved.";
    }
}
