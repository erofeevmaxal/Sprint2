using Unity.Entities;
using UnityEngine;

namespace Sprint2.Robots
{
    public struct RobotSpriteFrame : IBufferElementData
    {
        public UnityObjectRef<Sprite> Sprite;
    }

    public struct RobotSpriteLayout : IComponentData
    {
        public int MoveStart;
        public int MoveCount;

        public int BlinkStart;
        public int BlinkCount;

        public int ImpactStart;
        public int ImpactCount;
    }
}
