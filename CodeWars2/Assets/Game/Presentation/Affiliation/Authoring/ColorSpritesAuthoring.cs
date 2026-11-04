using Unity.Entities;
using UnityEngine;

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
                    Neutral = authoring.Neutral,
                    Blue = authoring.Blue,
                    Red = authoring.Red
                });
            }
        }
    }
}
