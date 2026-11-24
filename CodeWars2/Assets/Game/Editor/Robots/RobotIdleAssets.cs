using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Presentation.Arena;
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
            string art = "Assets/Art/Materials/Robots/Art/" + color + "/";
            var root = new GameObject(color + "Robot", typeof(SpriteRenderer), typeof(RobotIdleView));
            var renderer = root.GetComponent<SpriteRenderer>();
            var view = root.GetComponent<RobotIdleView>();
            root.transform.localScale = new Vector3(1.2f, 1.2f, 1);

            view.Renderer = renderer;
            view.InitialColor = color == "Blue" ? AffiliationColor.Blue : AffiliationColor.Red;
            view.Blue = LoadPalette("Blue");
            view.Red = LoadPalette("Red");
            view.Neutral = LoadPalette("Neutral");

            renderer.sprite = view.Idle;
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(art + "Robot.mat");
            renderer.sortingLayerName = ArenaRenderOrder.Objects;
            renderer.sortingOrder = 1;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + root.name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static RobotSpritePalette LoadPalette(string color)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Robots.png")
                .OfType<Sprite>().ToArray();
            return new RobotSpritePalette
            {
                Idle = sprites.Single(sprite => sprite.name == color + "_Idle"),
                Blink = sprites.Where(sprite => sprite.name.StartsWith(color + "_blink_"))
                    .OrderBy(sprite => sprite.name).ToArray()
            };
        }
    }
}
