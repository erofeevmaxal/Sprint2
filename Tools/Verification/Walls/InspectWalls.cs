using System.Linq;
using Sprint2.Arena;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectWalls
{
    public static string Run()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        if (!scene.IsValid() || !scene.isLoaded)
            scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        var roots = scene.GetRootGameObjects();
        return string.Join("\n", roots.SelectMany(root => root.GetComponentsInChildren<ArenaCollisionAuthoring>())
            .Select(wall => wall.name + " bounds=" + wall.GetComponent<MeshRenderer>().bounds))
            + "\nPoints:\n" + string.Join("\n", roots.SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>())
                .Select(point => point.name + " " + point.Type + " " + point.transform.position + " p=" + point.Probability))
            + "\nDirect objects:\n" + string.Join("\n", roots.SelectMany(root => root.GetComponentsInChildren<WorldObjectAuthoring>())
                .Select(item => item.name + " " + item.Type + " " + item.transform.position));
    }
}
