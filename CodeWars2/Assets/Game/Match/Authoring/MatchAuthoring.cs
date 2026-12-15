using Sprint2.Balance;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Match
{
    public sealed class MatchAuthoring : MonoBehaviour
    {
        public TextAsset Config;
        public GameObject RoundRobotPrefab;
        public GameObject Tank;
        public GameObject Big;
        public GameObject Spray;
        public GameObject Push;
        [Range(0, 1)] public int LocalPlayer;

        private sealed class MatchBaker : Baker<MatchAuthoring>
        {
            public override void Bake(MatchAuthoring authoring)
            {
                var balance = BalanceConfig.Read<RoundBalance>(this, authoring.Config);
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new MatchState
                {
                    RoundNumber = 1,
                    EnemyTerritoryDamagePerSecond = balance.EnemyTerritoryDamagePerSecond,
                    ProjectileLifetimeSeconds = Mathf.Max(0, balance.ProjectileLifetimeSeconds),
                    ProjectileMaxBounces = Mathf.Max(0, balance.ProjectileMaxBounces),
                    ProjectileFigureImpulse = Mathf.Max(0, balance.ProjectileFigureImpulse)
                });
                AddComponent(entity, new ArenaEvents());
                AddBuffer<WorldObjects.Combat.CombatEvent>(entity);
                AddComponent(entity, new RoundRoster
                {
                    RobotPrefab = GetEntity(authoring.RoundRobotPrefab, TransformUsageFlags.Dynamic),
                    MaxElixir = balance.MaxElixir,
                    ElixirPerSecond = balance.ElixirPerSecond,
                    InitialElixir = Mathf.Min(balance.InitialElixir, balance.MaxElixir),
                    DeploymentRotationDegreesPerSecond = Mathf.Max(0, balance.DeploymentRotationDegreesPerSecond)
                });
                var roster = AddBuffer<RobotRosterEntry>(entity);
                AddRobot(roster, authoring.RoundRobotPrefab, balance.CommonCost);
                AddRobot(roster, authoring.Tank, balance.TankCost);
                AddRobot(roster, authoring.Big, balance.BigCost);
                AddRobot(roster, authoring.Spray, balance.SprayCost);
                AddRobot(roster, authoring.Push, balance.PushCost);
                var deployment = AddBuffer<PlayerDeployment>(entity);
                for (int player = 0; player < 2; player++)
                    deployment.Add(new PlayerDeployment { Elixir = Mathf.Min(balance.InitialElixir, balance.MaxElixir) });
                AddComponent(entity, new LocalMatchSettings { Player = authoring.LocalPlayer });
                AddComponent(entity, new RoundClock
                {
                    Duration = balance.RoundDurationSeconds,
                    Remaining = balance.RoundDurationSeconds
                });
                AddComponent<RoundResult>(entity);
                AddBuffer<ScoredCell>(entity);
            }

            private void AddRobot(DynamicBuffer<RobotRosterEntry> roster, GameObject prefab, int cost)
            {
                roster.Add(new RobotRosterEntry
                {
                    Prefab = prefab == null ? Entity.Null : GetEntity(prefab, TransformUsageFlags.Dynamic),
                    Cost = cost
                });
            }
        }
    }
}
