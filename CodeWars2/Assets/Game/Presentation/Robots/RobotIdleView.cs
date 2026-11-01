using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    public sealed class RobotIdleView : MonoBehaviour
    {
        public SpriteRenderer Renderer;
        public Sprite Idle;
        public Sprite[] Blink;

        [Min(1)] public float FramesPerSecond = 30;
        [Min(0.1f)] public float BlinkInterval = 3.2f;
        [Min(0)] public float PhaseOffset;

        private IdleAnimation idleAnimation;

        private void OnEnable()
        {
            idleAnimation = new IdleAnimation(Blink.Length, FramesPerSecond, BlinkInterval, PhaseOffset);
            Renderer.sprite = Idle;
        }

        private void Update()
        {
            int frame = idleAnimation.Advance(Time.unscaledDeltaTime);
            Renderer.sprite = frame < 0 ? Idle : Blink[frame];
        }
    }
}
