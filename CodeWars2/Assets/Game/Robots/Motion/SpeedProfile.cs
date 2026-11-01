using Unity.Mathematics;

namespace Sprint2.Robots
{
    public static class SpeedProfile
    {
        public static void Configure(ref ActionProgress progress, RobotMotion motion, float amount, bool timed)
        {
            float acceleration = motion.AccelerationTime;
            float braking = motion.BrakingTime;
            float duration = timed ? amount : amount / motion.Speed + (acceleration + braking) * 0.5f;
            float peak = motion.Speed;

            if (timed && duration < acceleration + braking)
            {
                float scale = duration / (acceleration + braking);
                acceleration *= scale;
                braking *= scale;
                peak *= scale;
            }
            else if (!timed && duration < acceleration + braking)
            {
                float scale = math.sqrt(2 * amount / (motion.Speed * (acceleration + braking)));
                acceleration *= scale;
                braking *= scale;
                peak *= scale;
                duration = acceleration + braking;
            }

            progress.Duration = duration;
            progress.PeakSpeed = peak;
            progress.AccelerationTime = acceleration;
            progress.BrakingTime = braking;
        }

        // Integrating smoothstep over the tick avoids overshooting short commands.
        public static float Distance(ActionProgress progress, float time)
        {
            float t = math.clamp(time, 0, progress.Duration);
            float acceleration = progress.AccelerationTime;
            float brakeStart = progress.Duration - progress.BrakingTime;
            if (t < acceleration)
                return progress.PeakSpeed * acceleration * Integral(t / acceleration);

            float distance = progress.PeakSpeed * acceleration * 0.5f;
            distance += progress.PeakSpeed * (math.min(t, brakeStart) - acceleration);
            if (t > brakeStart)
            {
                float u = (t - brakeStart) / progress.BrakingTime;
                distance += progress.PeakSpeed * progress.BrakingTime * (u - Integral(u));
            }
            return distance;
        }

        private static float Integral(float t) => t * t * t - 0.5f * t * t * t * t;
    }
}
