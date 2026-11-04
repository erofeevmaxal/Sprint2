using Sprint2.Affiliation;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    public sealed class RobotIdleView : MonoBehaviour
    {
        public SpriteRenderer Renderer;
        public AffiliationColor InitialColor;
        public RobotSpritePalette Neutral;
        public RobotSpritePalette Blue;
        public RobotSpritePalette Red;

        public Sprite Idle => Palette.Idle;
        public Sprite[] Blink => Palette.Blink;

        [Min(1)] public float FramesPerSecond = 30;
        [Min(0.1f)] public float BlinkInterval = 3.2f;
        [Min(0)] public float PhaseOffset;

        private IdleAnimation idleAnimation;
        private AffiliationColor color;
        private bool hasColor;
        private int frame = -1;

        private RobotSpritePalette Palette => (hasColor ? color : InitialColor) switch
        {
            AffiliationColor.Blue => Blue,
            AffiliationColor.Red => Red,
            _ => Neutral
        };

        private void OnEnable()
        {
            frame = -1;
            SetColor(InitialColor);
            idleAnimation = new IdleAnimation(Blink.Length, FramesPerSecond, BlinkInterval, PhaseOffset);
        }

        private void Update()
        {
            frame = idleAnimation.Advance(Time.unscaledDeltaTime);
            Renderer.sprite = frame < 0 ? Idle : Blink[frame];
        }

        public void SetColor(AffiliationColor value)
        {
            color = value;
            hasColor = true;
            Renderer.sprite = frame < 0 ? Idle : Blink[frame];
        }
    }
}
