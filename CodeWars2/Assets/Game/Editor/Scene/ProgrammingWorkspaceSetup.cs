using Sprint2.Programming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sprint2.Editor
{
    public static class ProgrammingWorkspaceSetup
    {
        [MenuItem("Sprint2/Update Programming Workspace")]
        public static void Create()
        {
            const string editorPath = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
            ProgrammingBlockAppearance.Configure();
            ProgrammingWorkspaceAppearance.Fields();
            ProgrammingDialogSetup.Create();
            var editor = PrefabUtility.LoadPrefabContents(editorPath);
            ProgrammingToolsSetup.Configure(editor);
            PrefabUtility.SaveAsPrefabAsset(editor, editorPath);
            PrefabUtility.UnloadPrefabContents(editor);
            var shell = ProgrammingShellAssets.Create();

            var scene = EditorSceneManager.OpenScene(WindowsBuild.ScenePath);
            var existing = Object.FindFirstObjectByType<ProgrammingMenu>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            PrefabUtility.InstantiatePrefab(shell, scene);
            Camera.main.enabled = true;
            Camera.main.rect = new Rect(0, 0, 1, 1);
            Camera.main.backgroundColor = ProgrammingUiStyle.Background;
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Paints workspace saved: three view modes, collapsible toolbox, empty simulation panel.");
        }
    }
}
