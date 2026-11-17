using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectArena
{
    public static string Run()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        return "Perimeters: " + string.Join("; ", Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.name == "Perimeter").Select(f => f.gameObject.scene.path + " " + f.sharedMesh.name + " vertices=" + f.sharedMesh.vertexCount)) + "\n" + string.Join("\n", scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(t => t.name + " active=" + t.gameObject.activeSelf + " position=" + t.position +
                (t.TryGetComponent<MeshRenderer>(out var r) ? " bounds=" + r.bounds : "") +
                " components=" + string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name))));
    }
}
