Sprint2.Editor.StartMenuSceneSetup.Create();
return new
{
    scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
    prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
        "Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab") != null,
    scenes = System.Array.ConvertAll(UnityEditor.EditorBuildSettings.scenes, scene => scene.path)
};
