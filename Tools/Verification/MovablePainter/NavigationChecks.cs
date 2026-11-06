using System;
using System.Collections.Generic;
using System.Linq;
using Sprint2.Robots.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class PainterNavigationChecks
{
    public static object Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var data = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Game/Robots/Navigation/Assets/ArenaNavigation.asset");
        var instance = NavMesh.AddNavMeshData(data);
        try
        {
            const string scenePath = "Assets/Game/Scenes/WorldObjects.unity";
            var scene = SceneManager.GetSceneByPath(scenePath);
            bool loaded = scene.IsValid() && scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                foreach (var point in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>())
                             .Where(point => point.Type == WorldObjectType.MovablePoi))
                {
                    var position = SmoothNavigationPath.ToNav(point.transform.position);
                    if (!NavMesh.SamplePosition(position, out var hit, 0.15f, NavMesh.AllAreas)
                        || Vector3.Distance(position, hit.position) > 0.15f)
                        throw new Exception("Movable point intersects an obstacle: " + point.name);
                }
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
            var result = new List<object>();
            Vector3[] from = { new Vector3(-18, 0), new Vector3(-18, -6), new Vector3(-18, 6), new Vector3(0, -5) };
            Vector3[] to = { new Vector3(18, 0), new Vector3(18, 6), new Vector3(18, -6), new Vector3(0, 5) };
            for (int i = 0; i < from.Length; i++)
            {
                var raw = new NavMeshPath();
                NavMesh.SamplePosition(SmoothNavigationPath.ToNav(from[i]), out var a, 1, NavMesh.AllAreas);
                NavMesh.SamplePosition(SmoothNavigationPath.ToNav(to[i]), out var b, 1, NavMesh.AllAreas);
                bool reachable = NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, raw) && raw.status == NavMeshPathStatus.PathComplete;
                var points = new List<Vector3>();
                bool smooth = SmoothNavigationPath.Build(from[i], to[i], 1, points);
                if (!reachable || !smooth) throw new Exception("Expected a smooth complete path: " + from[i] + " → " + to[i]);
                foreach (var point in points)
                    if (!NavMesh.SamplePosition(SmoothNavigationPath.ToNav(point), out _, 0.08f, NavMesh.AllAreas))
                        throw new Exception("Rounded path leaves the walkable surface.");
                result.Add(new { from = from[i].ToString(), to = to[i].ToString(), reachable, smooth, corners = raw.corners.Length, samples = points.Count });
            }
            return result;
        }
        finally { instance.Remove(); }
    }
}
