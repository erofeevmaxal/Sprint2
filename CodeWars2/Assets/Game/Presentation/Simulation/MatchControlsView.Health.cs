using System.Collections.Generic;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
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
        private sealed class RobotHud
        {
            internal float Paint;
            internal double ChangedAt = double.NegativeInfinity;
            internal double Loss = double.NegativeInfinity;
            internal float LostShownAt = float.NegativeInfinity;
            internal uint SignalSequence;
            internal uint AssignmentSequence;
            internal float AssignedAt = float.NegativeInfinity;
            internal float PulseAt = float.NegativeInfinity;
            internal SignalColor PulseColor;
            internal bool PulseOff;
            internal Vector3 PulseOrigin;
            internal Vector3 PulseForward;
            internal float Reveal;
            internal int Frame;
        }

        private readonly Dictionary<Entity, RobotHud> robotHud = new();
        private readonly List<Entity> staleHud = new();
        private GUIStyle programTitle;

        private static Rect ProgramBadge(Vector2 healthPoint) =>
            new Rect(healthPoint.x - 10, healthPoint.y - 27, 21, 18);

        private static Vector2 HealthPoint(Vector2 center, Rect arena, Camera camera, float radius) =>
            center + Vector2.down * ((radius + 0.2f) * arena.height / (2 * camera.orthographicSize));

        private void DrawCombatHealth(Rect arena, Camera camera, Vector2 pointer)
        {
            if (Event.current.type != EventType.Repaint) return;
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(CombatHealth), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            double now = Composition.RobotSimulationGroup.Now(world);
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            staleHud.Clear();
            foreach (var item in robotHud.Keys)
                if (!manager.Exists(item)) staleHud.Add(item);
            foreach (var item in staleHud) robotHud.Remove(item);

            foreach (var entity in entities)
            {
                var health = manager.GetComponentData<CombatHealth>(entity);
                var position = manager.GetComponentData<LocalTransform>(entity).Position;
                bool robot = manager.HasComponent<RobotIdentity>(entity);
                bool hasAttack = robot && manager.HasComponent<RobotAttack>(entity);
                var attack = hasAttack ? manager.GetComponentData<RobotAttack>(entity) : default;
                RobotHud hud = null;
                if (robot)
                {
                    if (!robotHud.TryGetValue(entity, out hud))
                        robotHud[entity] = hud = new RobotHud { Paint = attack.Paint };
                    if (hud.Paint != attack.Paint) hud.ChangedAt = now;
                    hud.Paint = attack.Paint;
                }

                var uv = camera.WorldToViewportPoint(position);
                float bodyRadius = robot ? manager.GetComponentData<RobotMotion>(entity).Radius : 1.1f;
                var point = HealthPoint(new Vector2(arena.xMin + uv.x * arena.width, arena.yMax - uv.y * arena.height), arena, camera, bodyRadius);
                if (uv.z <= 0 || !arena.Contains(point)) continue;

                if (Editor.Covers(new Vector2(point.x, Screen.height - point.y))) continue;
                float radius = Mathf.Max(14, arena.height * bodyRadius * 0.5f / camera.orthographicSize);
                var center = RobotCenter(entity, arena, camera);
                bool hover = arena.Contains(pointer) && !Editor.Covers(new Vector2(pointer.x, Screen.height - pointer.y)) &&
                    (Vector2.Distance(center, pointer) <= radius || ProgramBadge(point).Contains(pointer));
                if (robot && CanControl(player, manager.GetComponentData<RobotIdentity>(entity).Player) &&
                    manager.HasComponent<ProgramExecutor>(entity))
                {
                    int slot = manager.GetComponentData<ProgramExecutor>(entity).ProgramSlot;
                    bool highlight = carrying;
                    if (slot >= 0 || highlight)
                    {
                        var badge = ProgramBadge(point);
                        if (hud.Frame != Time.frameCount)
                        {
                            hud.Reveal = Mathf.MoveTowards(hud.Reveal, hover && !highlight ? 1 : 0,
                                Time.unscaledDeltaTime * 5);
                            hud.Frame = Time.frameCount;
                        }
                        if (slot >= 0 && slot < Editor.ProgramCount && hud.Reveal > 0)
                            badge = RevealName(badge, arena, Editor.ProgramName(slot), hud.Reveal);
                        Plate(badge, entity == programTarget ? new Color(0.16f, 0.61f, 0.32f) :
                            highlight ? new Color(0.05f, 0.58f, 0.61f) : new Color(0.06f, 0.11f, 0.21f), 5);
                        GUI.Label(badge, slot < 0 ? "+" : (slot + 1).ToString(), PriceLabel);
                    }
                }
                bool rescuing = TrainingSession.Active && TrainingSession.Stage == TrainingStage.Rescue && entity == lessonArena.Shooter;
                bool show = rescuing || !robot || hover || now - health.HitAt < 2 || now - health.HealedAt < 2 || now - hud.ChangedAt < 2;
                if (show)
                {
                    float width = robot ? 45 : 70;
                    DrawBar(new Rect(point.x - width * 0.5f, point.y - 6, width, 6),
                        health.Current / health.Maximum, now - health.HitAt < 0.3
                            ? new Color(1, 0.25f, 0.25f) : new Color(0.38f, 0.87f, 0.45f));
                }

                if (hasAttack)
                {
                    if ((hover || now - hud.ChangedAt < 2) && attack.MaxPaint > 0)
                        DrawBar(new Rect(point.x - 22.5f, point.y + 1, 45, 5),
                            attack.Paint / attack.MaxPaint, Held);

                    if (attack.Legacy && now - attack.BlockedAt < 1.2)
                        GUI.Box(new Rect(point.x - 123, point.y - 34, 246, 24),
                            "Нельзя стрелять на чужой территории");
                }
            }
        }

        private Rect RevealName(Rect badge, Rect arena, string title, float reveal)
        {
            programTitle ??= new GUIStyle(PriceLabel) { richText = false, fontSize = 12 };
            var text = new GUIContent(title);
            float width = Mathf.Min(arena.width - 40, programTitle.CalcSize(text).x + 16);
            float shown = width * Mathf.SmoothStep(0, 1, reveal);
            badge.x = Mathf.Min(badge.x, arena.xMax - shown - badge.width - 4);
            Plate(new Rect(badge.x, badge.y, badge.width + shown, badge.height), Navy, 5);
            GUI.BeginGroup(new Rect(badge.xMax, badge.y, shown, badge.height));
            GUI.Label(new Rect(0, 0, width, badge.height), text, programTitle);
            GUI.EndGroup();
            return badge;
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
