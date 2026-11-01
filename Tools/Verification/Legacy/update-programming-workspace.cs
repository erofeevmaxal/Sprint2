Sprint2.Editor.ProgrammingWorkspaceSetup.Create();
return new
{
    scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
    shell = UnityEngine.Object.FindFirstObjectByType<Sprint2.Programming.ProgrammingMenu>() != null,
    camera = UnityEngine.Camera.main.enabled
};
