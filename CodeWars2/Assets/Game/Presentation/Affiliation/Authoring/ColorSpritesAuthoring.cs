using Unity.Entities;
using UnityEngine;
using Sprint2.WorldObjects;

namespace Sprint2.Presentation.Affiliation
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ColorSpritesAuthoring : MonoBehaviour
    {
        public Sprite Neutral;
        public Sprite Blue;
        public Sprite Red;

        private sealed class ColorSpritesBaker : Baker<ColorSpritesAuthoring>
        {
            public override void Bake(ColorSpritesAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new ColorSpriteSet
                {
                    ColorSource = GetEntity(authoring.GetComponentInParent<WorldObjectAuthoring>().gameObject,
                        TransformUsageFlags.Dynamic),
                    Neutral = authoring.Neutral,
                    Blue = authoring.Blue,
                    Red = authoring.Red
                });
            }
        }
    }
}
