using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private static Rect ProgramBadge(Vector2 healthPoint) =>
            new Rect(healthPoint.x - 10, healthPoint.y - 27, 21, 18);

        private static Vector2 HealthPoint(Vector2 center, Rect arena, Camera camera) =>
            center + Vector2.down * (1.3f * arena.height / (2 * camera.orthographicSize));

        private void DrawCombatHealth(Rect arena, Camera camera, Vector2 pointer)
        {
            if (Event.current.type != EventType.Repaint) return;
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(CombatHealth), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            double now = world.Time.ElapsedTime;
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            foreach (var entity in entities)
            {
                var health = manager.GetComponentData<CombatHealth>(entity);
                var position = manager.GetComponentData<LocalTransform>(entity).Position;
                var uv = camera.WorldToViewportPoint(position);
                var point = HealthPoint(new Vector2(arena.xMin + uv.x * arena.width, arena.yMax - uv.y * arena.height), arena, camera);
                if (uv.z <= 0 || !arena.Contains(point)) continue;

                if (Editor.Covers(new Vector2(point.x, Screen.height - point.y))) continue;
                bool robot = manager.HasComponent<RobotIdentity>(entity);
                if (robot && manager.GetComponentData<RobotIdentity>(entity).Player == player &&
                    manager.HasComponent<ProgramExecutor>(entity))
                {
                    int slot = manager.GetComponentData<ProgramExecutor>(entity).ProgramSlot;
                    bool highlight = carrying;
                    if (slot >= 0 || highlight)
                    {
                        var badge = ProgramBadge(point);
                        Plate(badge, entity == programTarget ? new Color(0.16f, 0.61f, 0.32f) :
                            highlight ? new Color(0.05f, 0.58f, 0.61f) : new Color(0.06f, 0.11f, 0.21f), 5);
                        GUI.Label(badge, slot < 0 ? "+" : (slot + 1).ToString(), PriceLabel);
                    }
                }
                var hover = new Rect(point.x - 27, point.y, 54, 49);
                bool rescuing = TrainingSession.Active && TrainingSession.Stage == TrainingStage.Rescue && entity == lessonArena.Shooter;
                bool show = rescuing || !robot || hover.Contains(pointer) || now - health.HitAt < 2;
                if (show)
                {
                    float width = robot ? 45 : 70;
                    DrawBar(new Rect(point.x - width * 0.5f, point.y - 6, width, 6),
                        health.Current / health.Maximum, now - health.HitAt < 0.3
                            ? new Color(1, 0.25f, 0.25f) : new Color(0.38f, 0.87f, 0.45f));
                }

                if (robot && manager.HasComponent<RobotAttack>(entity))
                {
                    var attack = manager.GetComponentData<RobotAttack>(entity);
                    if (arena.Contains(pointer) && hover.Contains(pointer))
                        HoverRobot(attack.Kind, hover, arena);

                    if (now - attack.BlockedAt < 1.2)
                        GUI.Box(new Rect(point.x - 123, point.y - 34, 246, 24),
                            "Нельзя стрелять на чужой территории");
                }
            }
        }

        private static void DrawBar(Rect area, float fraction, Color color)
        {
            var previous = GUI.color;
            GUI.color = new Color(0.08f, 0.1f, 0.15f, 0.95f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = color;
            area.width *= Mathf.Clamp01(fraction);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
