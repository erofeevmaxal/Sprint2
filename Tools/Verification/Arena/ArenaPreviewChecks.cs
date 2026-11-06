using System;
using System.Linq;
using Sprint2.Presentation.Robots;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ArenaPreviewChecks
{
    public static string[] Run()
    {
        if (EditorApplication.isPlaying)
            throw new Exception("These checks require Edit Mode.");

        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
        var roots = scene.GetRootGameObjects();
        var bases = roots.Single(root => root.name == "PlayerBases");
        var views = bases.GetComponentsInChildren<RobotIdleView>();
        if (views.Length != 4 || bases.transform.childCount != 2)
            throw new Exception("Expected two player bases with four robots.");

        foreach (Transform playerBase in bases.transform)
        {
            if (playerBase.GetComponentsInChildren<RobotIdleView>().Length != 2)
                throw new Exception("Each player base must contain two robots.");
        }

        foreach (var view in views)
        {
            if (PrefabUtility.GetCorrespondingObjectFromSource(view) == null
                || view.Renderer == null || view.Idle == null || view.Blink.Length != 12
                || view.Blink.Any(frame => frame == null) || view.Renderer.sharedMaterial == null)
                throw new Exception("Robot prefab or idle animation references are incomplete.");
        }

        var arenaScene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        var arena = arenaScene.GetRootGameObjects().Single(root => root.name == "Arena");
        if (arena.GetComponentsInChildren<MeshRenderer>().Length != 11)
            throw new Exception("Expected the restored arena geometry.");

        var mainCamera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>())
            .Single(camera => camera.CompareTag("MainCamera"));
        var image = roots.SelectMany(root => root.GetComponentsInChildren<RawImage>(true))
            .Single(component => component.name == "ArenaImage");
        if (mainCamera.targetTexture == null || image.texture != mainCamera.targetTexture)
            throw new Exception("The arena camera and viewport must share the render texture.");

        foreach (var root in roots)
            if (root.GetComponentsInChildren<Component>(true).Any(component => component == null))
                throw new Exception("Scene contains a missing script.");

        var idle = new IdleAnimation(12, 30, 3.2f, 1);
        if (idle.Advance(0) != -1)
            throw new Exception("Expected the resting sprite between blinks.");
        int blinkFrame = idle.Advance(2.25f);
        if (blinkFrame < 0 || blinkFrame >= 12 || idle.Advance(0.4f) != -1)
            throw new Exception("Idle animation must cycle between blink frames and rest.");

        if (scene.isDirty)
            throw new Exception("The prepared scene has not been saved.");

        return new[]
        {
            "Saved scenes: restored arena in WorldObjects and four prefab robots in Main, two per base.",
            "Idle sprites, 12 blink frames per robot and materials are assigned.",
            "Arena camera and editor viewport share the render texture; no missing scripts.",
            "Object idle timeline cycles through blinking and resting without an ECS world or simulation clock.",
            "Play Mode was not entered."
        };
    }
}
