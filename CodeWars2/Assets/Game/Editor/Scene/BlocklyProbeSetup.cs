using System;
using System.IO;
using Gree.UnityWebView;
using Sprint2.Programming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class BlocklyProbeSetup
    {
        public const string ScenePath = "Assets/Game/Scenes/BlocklyProbe.unity";

        public static void Create()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Exit Play Mode and save the active scene first.");
            if (File.Exists(ScenePath)) throw new InvalidOperationException("Probe scene already exists.");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.05f, 0.08f);
            var root = new GameObject("BlocklyWebView", typeof(WebViewObject), typeof(BlocklyProbe));
            root.GetComponent<BlocklyProbe>().WebView = root.GetComponent<WebViewObject>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Game/Prefabs/BlocklyProbe.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            PrefabUtility.InstantiatePrefab(prefab, scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);
            AssetDatabase.SaveAssets();
        }
    }
}
