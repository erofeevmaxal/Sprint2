using Sprint2.Affiliation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    [RequireComponent(typeof(RobotIdleView))]
    [ExecuteAlways]
    public sealed partial class RobotEntityView : MonoBehaviour
    {
        private static readonly int RedTeam = Shader.PropertyToID("_RedTeam");

        [Range(0, 1)] public int Player;
        [Min(0)] public int Slot;
        public Sprite[] Bodies;
        public Sprite[] TutorialBodies;
        public SpriteRenderer Gear;
        public Sprite[] GearByKind;

        private World world;
        private Entity entity;
        private EntityQuery query;
        private RobotIdleView appearance;
        private MaterialPropertyBlock bodyProperties;
        private AffiliationColor? bodyColor;

        private void Awake()
        {
            appearance = GetComponent<RobotIdleView>();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
#if UNITY_EDITOR
                UpdateEditorPose();
#endif
                return;
            }

            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                query = world.EntityManager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform), typeof(ColorAffiliation));
            }

            if (entity == Entity.Null || !world.EntityManager.Exists(entity))
            {
                entity = Entity.Null;
                using var entities = query.ToEntityArray(Allocator.Temp);
                foreach (var candidate in entities)
                {
                    var identity = world.EntityManager.GetComponentData<RobotIdentity>(candidate);
                    if (identity.Player == Player && identity.Slot == Slot)
                    {
                        entity = candidate;
                        break;
                    }
                }
            }

            if (entity == Entity.Null) return;
            var pose = world.EntityManager.GetComponentData<LocalTransform>(entity);
            var team = world.EntityManager.GetComponentData<ColorAffiliation>(entity).Color;
            float diameter = 0;
            CombatHealth health = default;
            RobotAttack attack = default;
            if (world.EntityManager.HasComponent<CombatHealth>(entity))
            {
                health = world.EntityManager.GetComponentData<CombatHealth>(entity);
                attack = world.EntityManager.GetComponentData<RobotAttack>(entity);
                float pulse = Mathf.Clamp01(1 - (float)(Composition.RobotSimulationGroup.Now(world) - System.Math.Max(health.HitAt, attack.BlockedAt)) / 0.45f);
                appearance.enabled = false;
                appearance.Renderer.sprite = (attack.Legacy ? TutorialBodies : Bodies)[(int)attack.Kind];
                diameter = 2 * world.EntityManager.GetComponentData<RobotMotion>(entity).Radius;
                var sprite = appearance.Renderer.sprite;
                float scale = attack.Legacy ? 1.2f : diameter * sprite.pixelsPerUnit / Mathf.Max(sprite.rect.width, sprite.rect.height);
                transform.localScale = new Vector3(scale, scale, 1);
                ApplyBodyColor(team);
                appearance.Renderer.color = Color.Lerp(Color.white, new Color(1, 0.2f, 0.2f), pulse);
                if (Gear != null) Gear.enabled = false;
            }
            else appearance.SetColor(team);

            Vector3 position = new Vector3(pose.Position.x, pose.Position.y, transform.position.z);
            Quaternion rotation = pose.Rotation;
            if (world.EntityManager.HasComponent<ProgramExecution>(entity))
            {
                var execution = world.EntityManager.GetComponentObject<ProgramExecution>(entity);
                float age = (float)(Composition.RobotSimulationGroup.Now(world) - execution.LostAt);
                if (age < 1.2f)
                {
                    float fade = 1 - age / 1.2f;
                    rotation *= Quaternion.Euler(0, 0, 32 * Mathf.Sin(age * 14) * fade);
                    position += new Vector3(Mathf.Sin(age * 64), Mathf.Cos(age * 47), 0) * (0.075f * fade);
                }
            }
            transform.SetPositionAndRotation(position, rotation);
            if (diameter > 0) UpdateEffects(attack, health, team, diameter);
        }

        private void ApplyBodyColor(AffiliationColor team)
        {
            if (bodyColor == team) return;

            bodyProperties ??= new MaterialPropertyBlock();
            var renderer = appearance.Renderer;
            renderer.GetPropertyBlock(bodyProperties);
            bodyProperties.SetFloat(RedTeam, team == AffiliationColor.Red ? 1 : 0);
            renderer.SetPropertyBlock(bodyProperties);
            bodyColor = team;
        }

#if UNITY_EDITOR
        private void UpdateEditorPose()
        {
            if (gameObject.scene.name != "Main") return;
            foreach (var body in FindObjectsByType<RobotBodyAuthoring>(FindObjectsSortMode.None))
            {
                if (body.gameObject.scene.name != "Simulation" || body.Player != Player || body.Slot != Slot) continue;

                var position = body.transform.position;
                position.z = transform.position.z;
                var rotation = body.transform.rotation;
                if (transform.position != position || transform.rotation != rotation)
                {
                    transform.SetPositionAndRotation(position, rotation);
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
                }
                return;
            }
        }
#endif

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) query.Dispose();
            world = null;
            entity = Entity.Null;
        }
    }
}
