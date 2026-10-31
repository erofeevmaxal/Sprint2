using Sprint2.Programming.Execution;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Robots
{
    public sealed class RobotBaker : Baker<RobotAuthoring>
    {
        public override void Bake(RobotAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            Vector3 position = authoring.transform.position;
            Vector3 forward = authoring.transform.rotation * Vector3.down;
            var spawnPosition = new float2(position.x, position.y);

            AddComponent(entity, new RobotIdentity
            {
                ProgramSlot = authoring.ProgramSlot,
                SpawnPosition = spawnPosition,
                ForwardDirection = new float2(forward.x, forward.y),
                MovementSpeed = authoring.Speed,
                CollisionRadius = authoring.Radius
            });

            AddComponent(entity, new RobotMotion
            {
                Position = spawnPosition,
                TargetPosition = spawnPosition,
                ImpactElapsedTime = RobotMotion.NoImpact
            });

            AddComponent<ProgramExecution>(entity);
            AddComponent<ProgramRequest>(entity);
            AddBuffer<ForwardInstruction>(entity);

            BakeAnimationFrames(entity, authoring);
        }

        private void BakeAnimationFrames(Entity entity, RobotAuthoring authoring)
        {
            var frames = AddBuffer<RobotSpriteFrame>(entity);
            var layout = new RobotSpriteLayout();
            frames.Add(new RobotSpriteFrame { Sprite = authoring.Idle });

            layout.MoveStart = frames.Length;
            layout.MoveCount = authoring.Move.Length;
            AppendFrames(frames, authoring.Move);

            layout.BlinkStart = frames.Length;
            layout.BlinkCount = authoring.Blink.Length;
            AppendFrames(frames, authoring.Blink);

            layout.ImpactStart = frames.Length;
            layout.ImpactCount = authoring.Impact.Length;
            AppendFrames(frames, authoring.Impact);

            AddComponent(entity, layout);
        }

        private static void AppendFrames(DynamicBuffer<RobotSpriteFrame> frames, Sprite[] sprites)
        {
            foreach (var sprite in sprites)
                frames.Add(new RobotSpriteFrame { Sprite = sprite });
        }
    }
}
