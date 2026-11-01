using System.Linq;
using Sprint2.Presentation.Robots;
using UnityEditor;
using UnityEngine;

namespace Sprint2.Editor
{
    internal static class RobotIdleAssets
    {
        internal const string PrefabFolder = "Assets/Game/Robots/Prefabs/";

        internal static GameObject Create(string color)
        {
            string art = "Assets/Game/Robots/Art/" + color + "/";
            var root = new GameObject(color + "Robot", typeof(SpriteRenderer), typeof(RobotIdleView));
            var renderer = root.GetComponent<SpriteRenderer>();
            var view = root.GetComponent<RobotIdleView>();

            view.Renderer = renderer;
            view.Idle = AssetDatabase.LoadAssetAtPath<Sprite>(art + "Idle.png");
            view.Blink = AssetDatabase.LoadAllAssetsAtPath(art + "blink.png").OfType<Sprite>()
                .OrderBy(sprite => sprite.name).ToArray();

            renderer.sprite = view.Idle;
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(art + "Robot.mat");
            renderer.sortingOrder = 1;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + root.name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
