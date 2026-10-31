using Sprint2.Robots;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    [DisableAutoCreation]
    public partial class RobotSpriteSystem : SystemBase
    {
        private const int IdleFrameIndex = 0;
        private const float MovementFramesPerSecond = 24;
        private const float ActionFramesPerSecond = 30;
        private const float BlinkInterval = 3.2f;
        private const float BlinkDuration = 0.4f;

        protected override void OnUpdate()
        {
            foreach (var (motion, layout, frames, entity) in SystemAPI.Query<RefRO<RobotMotion>,
                RefRO<RobotSpriteLayout>, DynamicBuffer<RobotSpriteFrame>>().WithAll<SpriteRenderer>().WithEntityAccess())
            {
                int frameIndex = GetFrameIndex(motion.ValueRO, layout.ValueRO);
                var renderer = EntityManager.GetComponentObject<SpriteRenderer>(entity);
                renderer.sprite = frames[frameIndex].Sprite.Value;
            }
        }

        private static int GetFrameIndex(RobotMotion motion, RobotSpriteLayout clips)
        {
            if (motion.ImpactElapsedTime >= 0)
            {
                int impactFrame = (int)(motion.ImpactElapsedTime * ActionFramesPerSecond);
                return clips.ImpactStart + math.min(impactFrame, clips.ImpactCount - 1);
            }

            if (motion.IsMoving)
            {
                int movementFrame = (int)(motion.AnimationElapsedTime * MovementFramesPerSecond);
                return clips.MoveStart + movementFrame % clips.MoveCount;
            }

            float blinkTime = motion.AnimationElapsedTime % BlinkInterval;
            if (blinkTime >= BlinkDuration)
                return IdleFrameIndex;

            int blinkFrame = (int)(blinkTime * ActionFramesPerSecond);
            return clips.BlinkStart + math.min(blinkFrame, clips.BlinkCount - 1);
        }
    }
}
