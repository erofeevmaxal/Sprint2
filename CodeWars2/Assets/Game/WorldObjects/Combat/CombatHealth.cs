using Sprint2.Affiliation;
using Sprint2.Robots.Shooting;
using Unity.Transforms;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Combat
{
    public struct CombatHealth : IComponentData
    {
        public float Current;
        public float Maximum;
        public float TerritoryTimer;
        public double HitAt;
        public double HealedAt;
        public bool OnEnemyTerritory;

        public static CombatHealth Full(float maximum) => new CombatHealth
        {
            Current = maximum,
            Maximum = maximum,
            HealedAt = double.NegativeInfinity,
            HitAt = double.NegativeInfinity
        };

        internal void Damage(float amount, double now)
        {
            Current = Unity.Mathematics.math.max(0, Current - amount);
            HitAt = now;
        }

        internal static bool Hit(EntityManager manager, Entity target, AffiliationColor attacker,
            float2 direction, float damage, double now, float healing = 0)
        {
            if (!manager.HasComponent<CombatHealth>(target)) return false;

            if (manager.HasComponent<Match.TrainingBaseShield>(target)) return true;

            var defender = manager.GetComponentData<ColorAffiliation>(target).Color;
            var health = manager.GetComponentData<CombatHealth>(target);
            if (healing > 0 && attacker == defender && health.Current > 0 && health.Current < health.Maximum)
            {
                health.Current = math.min(health.Maximum, health.Current + healing);
                health.HealedAt = now;
                manager.SetComponentData(target, health);
            }
            else if (attacker != defender && attacker != AffiliationColor.Neutral)
            {
                if (manager.HasComponent<RobotAttack>(target) &&
                    manager.GetComponentData<RobotAttack>(target) is { Legacy: true, Kind: RobotKind.Tank })
                {
                    var pose = manager.GetComponentData<LocalTransform>(target);
                    var forward = math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
                    if (math.dot(forward, -direction) >= 0.5f)
                    {
                        if (manager.HasComponent<Match.TrainingArmor>(target))
                            manager.SetComponentData(target, new Match.TrainingArmor { Blocked = true });
                        return true;
                    }
                }

                health.Damage(damage, now);
                manager.SetComponentData(target, health);
            }

            return true;
        }
    }
}
