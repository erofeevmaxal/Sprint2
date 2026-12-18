using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Unity.Collections;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private const float LossDuration = 2.2f;
        private const float PulseDuration = 0.85f;

        // Draw above badges, bars and assignment feedback, even if the health bar is outside the viewport.
        private void DrawRobotFeedback(Rect arena, Camera camera, int player, Rect controls)
        {
            var manager = world.EntityManager;
            DrawDeathSignals(arena, camera);
            using var robots = programTargets.ToEntityArray(Allocator.Temp);
            foreach (var robot in robots)
            {
                if (!robotHud.TryGetValue(robot, out var hud)) continue;
                var executor = manager.GetComponentData<ProgramExecutor>(robot);
                bool own = CanControl(player, executor.Player);
                if (!own && !Multiplayer.LanSession.Active) continue;
                var execution = manager.GetComponentObject<ProgramExecution>(robot);
                var center = RobotCenter(robot, arena, camera);
                if (!own && execution.AssignmentSequence != hud.AssignmentSequence)
                {
                    hud.AssignmentSequence = execution.AssignmentSequence;
                    hud.AssignedAt = Time.unscaledTime;
                    sounds.AssignProgram();
                }
                if (!arena.Contains(center))
                {
                    hud.SignalSequence = execution.SignalSequence;
                    continue;
                }

                var bounds = arena;
                if (center.x >= controls.xMin - 90 && center.x <= controls.xMax + 90)
                    bounds.yMax = controls.yMin;
                if (!own && Time.unscaledTime - hud.AssignedAt < 1.2f)
                {
                    EnsureCardStyles();
                    var matrix = GUI.matrix;
                    var tint = GUI.color;
                    float elapsed = Time.unscaledTime - hud.AssignedAt;
                    GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1.2f - elapsed) * 4));
                    DrawProgramCard(bounds, center, "Программа", (executor.ProgramSlot + 1).ToString(),
                        Accepted, 81 + elapsed * 16, 1, 0);
                    GUI.matrix = matrix;
                    GUI.color = tint;
                }
                if (own && !double.IsNegativeInfinity(execution.LostAt))
                {
                    if (hud.Loss != execution.LostAt)
                    {
                        hud.Loss = execution.LostAt;
                        hud.LostShownAt = Time.unscaledTime;
                        sounds?.RejectProgram();
                    }
                    float age = Time.unscaledTime - hud.LostShownAt;
                    if (age < LossDuration) DrawLostTarget(bounds, center, age);
                    continue;
                }

                hud.Loss = double.NegativeInfinity;
                float ageSincePulse = Time.unscaledTime - hud.PulseAt;
                bool changed = hud.PulseColor != execution.SentColor || hud.PulseOff != execution.SentOff;
                if (execution.SignalSequence != hud.SignalSequence && (!changed || ageSincePulse >= 0.3f))
                {
                    hud.SignalSequence = execution.SignalSequence;
                    if (changed || ageSincePulse >= PulseDuration)
                    {
                        var pose = manager.GetComponentData<LocalTransform>(robot);
                        hud.PulseOrigin = pose.Position;
                        hud.PulseForward = (Quaternion)pose.Rotation * Vector3.down;
                        hud.PulseAt = Time.unscaledTime;
                        hud.PulseColor = execution.SentColor;
                        hud.PulseOff = execution.SentOff;
                        if (!hud.PulseOff) sounds?.GiveSignal();
                        ageSincePulse = 0;
                    }
                }
                if (ageSincePulse >= PulseDuration) continue;

                var origin = camera.WorldToViewportPoint(hud.PulseOrigin);
                var forward = camera.WorldToViewportPoint(hud.PulseOrigin + hud.PulseForward) - origin;
                var start = new Vector2(arena.xMin + origin.x * arena.width, arena.yMax - origin.y * arena.height);
                var direction = new Vector2(forward.x * arena.width, -forward.y * arena.height);
                DrawSignalPulse(bounds, start, direction, RuleEditor.SignalColors[(int)hud.PulseColor],
                    hud.PulseOff, ageSincePulse / PulseDuration);
            }
        }

        private uint lastDeathSignal;

        private void DrawDeathSignals(Rect arena, Camera camera)
        {
            double now = Composition.RobotSimulationGroup.Now(world);
            foreach (var pulse in world.GetExistingSystemManaged<ProgramExecutorSystem>().DeathSignals)
            {
                float t = (float)(now - pulse.SentAt) / PulseDuration;
                if (t >= 1) continue;
                if (pulse.Id > lastDeathSignal)
                {
                    lastDeathSignal = pulse.Id;
                    if (!pulse.Off) sounds.GiveSignal();
                }
                var uv = camera.WorldToViewportPoint((Vector2)pulse.Position);
                var at = new Vector2(arena.xMin + uv.x * arena.width, arena.yMax - uv.y * arena.height);
                if (arena.Contains(at))
                    DrawSignalPulse(arena, at, Vector2.up * 20, RuleEditor.SignalColors[(int)pulse.Color], pulse.Off, Mathf.Max(0, t));
            }
        }

        private void DrawLostTarget(Rect arena, Vector2 center, float age)
        {
            EnsureCardStyles();
            var tint = GUI.color;
            var matrix = GUI.matrix;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((LossDuration - age) * 4));
            float pop = 1 - Mathf.Exp(-age * 13) * Mathf.Cos(age * 22);
            DrawProgramCard(arena, center, "Цель не определена", "!", new Color(1, 0.38f, 0.4f),
                70 + 12 * pop + age * 9, 0.86f + pop * 0.14f, 0);
            GUI.matrix = matrix;
            GUI.color = tint;
        }

        private static Vector2 PulsePosition(Vector2 origin, Vector2 forward, float t)
        {
            float launch = Mathf.Clamp01(t / 0.38f);
            float distance = Mathf.Clamp(forward.magnitude * 1.65f, 29, 64);
            float rise = Mathf.Clamp01((t - 0.26f) / 0.74f);
            float drift = Mathf.Sin(rise * 5) * 5 + (forward.y > 0 ? 26 * rise : 0);
            return origin + forward.normalized * (distance * launch * (2 - launch)) +
                new Vector2(drift, -79 * rise * rise);
        }

        private static void DrawSignalPulse(Rect arena, Vector2 center, Vector2 direction, Color color, bool off, float t)
        {
            var at = PulsePosition(center, direction, t);
            at.x = Mathf.Clamp(at.x, arena.xMin + 16, arena.xMax - 16);
            at.y = Mathf.Clamp(at.y, arena.yMin + 16, arena.yMax - 16);
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, (t - 0.62f) / 0.38f));
            float radius = 14 - 5 * Mathf.Exp(-t * 10) * Mathf.Cos(t * 19);
            Rect Disc(float r) => new Rect(at.x - r, at.y - r, 2 * r, 2 * r);

            for (int i = 0; i < 2; i++)
            {
                float wave = (t - 0.18f * i) / 0.72f;
                if (wave < 0 || wave >= 1) continue;
                float r = radius + 16 * wave;
                var ring = color;
                ring.a = 0.8f * (1 - wave);
                GUI.DrawTexture(Disc(r), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, ring, 2, r);
            }

            Plate(Disc(radius), color, radius);
            Plate(Disc(radius - 2), Navy, radius);
            if (off) Plate(new Rect(at.x - 7, at.y - 2, 14, 4), color, 2);
            else
            {
                Plate(Disc(radius * 0.59f), color, radius);
                Plate(new Rect(at.x - 4, at.y - 5, 6, 4), new Color(1, 1, 1, 0.75f), 2);
            }
            GUI.color = previous;
        }
    }
}
