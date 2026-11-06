using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RestoreStationaryPlacement
{
    public static string Run()
    {
        string original = File.ReadAllText("../Tools/Verification/MovablePainter/Artifacts/WorldObjects.before.unity");
        var saved = Regex.Split(original, @"(?m)^--- !u!1001").Where(part => part.Contains("guid: aa62a96e15e2a884e99c68e6b061ad53"))
            .Select(part => new
            {
                Name = Regex.Match(part, @"propertyPath: m_Name\s+value: ([^\r\n]+)").Groups[1].Value,
                X = float.Parse(Regex.Match(part, @"propertyPath: m_LocalPosition.x\s+value: ([^\r\n]+)").Groups[1].Value, CultureInfo.InvariantCulture),
                Y = float.Parse(Regex.Match(part, @"propertyPath: m_LocalPosition.y\s+value: ([^\r\n]+)").Groups[1].Value, CultureInfo.InvariantCulture)
            }).Where(item => !string.IsNullOrEmpty(item.Name)).ToArray();
        if (saved.Length != 5) throw new Exception("Expected five original stationary placements.");
        const string path = "Assets/Game/Scenes/WorldObjects.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool loaded = scene.IsValid() && scene.isLoaded;
        if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var points = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>())
            .Where(point => point.Type == WorldObjectType.StationaryPoi).OrderBy(point => point.ObjectId).ToArray();
        for (int i = 0; i < saved.Length; i++)
        {
            points[i].name = saved[i].Name;
            points[i].transform.position = new Vector3(saved[i].X, saved[i].Y, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(points[i].gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(points[i].transform);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!loaded) EditorSceneManager.CloseScene(scene, true);
        return string.Join("; ", saved.Select(item => item.Name + " " + item.X + "," + item.Y));
    }
}
