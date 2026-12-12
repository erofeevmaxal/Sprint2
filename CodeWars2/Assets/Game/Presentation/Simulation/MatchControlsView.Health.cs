using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private void DrawCombatHealth(Rect arena, Camera camera, Vector2 pointer)
        {
            if (Event.current.type != EventType.Repaint) return;
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(CombatHealth), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            double now = world.Time.ElapsedTime;
            foreach (var entity in entities)
            {
                var health = manager.GetComponentData<CombatHealth>(entity);
                var position = manager.GetComponentData<LocalTransform>(entity).Position;
                var uv = camera.WorldToViewportPoint(new Vector3(position.x, position.y + 1.3f, position.z));
                var point = new Vector2(arena.xMin + uv.x * arena.width, arena.yMax - uv.y * arena.height);
                if (uv.z <= 0 || !arena.Contains(point)) continue;

                bool robot = manager.HasComponent<RobotIdentity>(entity);
                var hover = new Rect(point.x - 27, point.y, 54, 49);
                bool show = !robot || hover.Contains(pointer) || now - health.HitAt < 2;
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
