namespace Sprint2.Presentation.Robots
{
    public sealed class IdleAnimation
    {
        private readonly int frameCount;
        private readonly float framesPerSecond;
        private readonly float interval;
        private float elapsed;

        public IdleAnimation(int frameCount, float framesPerSecond, float interval, float phaseOffset)
        {
            this.frameCount = frameCount;
            this.framesPerSecond = framesPerSecond;
            this.interval = interval;
            elapsed = phaseOffset;
        }

        // A negative index means the resting sprite between blinks.
        public int Advance(float deltaTime)
        {
            elapsed = (elapsed + deltaTime) % interval;
            int frame = (int)(elapsed * framesPerSecond);
            return frame < frameCount ? frame : -1;
        }
    }
}
