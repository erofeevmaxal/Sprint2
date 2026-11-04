using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Affiliation
{
    public struct ColorSpriteSet : IComponentData
    {
        public Entity ColorSource;

        public UnityObjectRef<Sprite> Neutral;
        public UnityObjectRef<Sprite> Blue;
        public UnityObjectRef<Sprite> Red;
    }
}
