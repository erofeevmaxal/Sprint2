using Sprint2.Balance;
using Sprint2.Robots;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Match
{
    public sealed class MatchAuthoring : MonoBehaviour
    {
        public TextAsset Config;
        public GameObject RoundRobotPrefab;
        public GameObject Turtle;
        public GameObject Healer;
        public GameObject Ram;
        public GameObject Push;
        public GameObject[] TutorialRobots;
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
                    ScoreIntervalSeconds = balance.ScoreIntervalSeconds,
                    EnemyTerritoryDamagePerSecond = balance.EnemyTerritoryDamagePerSecond,
                    ProjectileLifetimeSeconds = Mathf.Max(0, balance.ProjectileLifetimeSeconds),
                    ProjectileMaxBounces = Mathf.Max(0, balance.ProjectileMaxBounces),
                    ProjectileFigureImpulse = Mathf.Max(0, balance.ProjectileFigureImpulse)
                });
                AddComponent(entity, new ArenaEvents());
                AddBuffer<WorldObjects.Paint.PaintBurst>(entity);
                var windows = AddBuffer<CodingWindow>(entity);
                if (balance.CodingTimes != null)
                    foreach (var window in balance.CodingTimes)
                        if (window.At >= 0 && window.Seconds > 0 && window.CountStep > 0 &&
                            window.FightSeconds > 0 && window.TitleHold > 0)
                            windows.Add(window);
                AddBuffer<WorldObjects.Combat.CombatEvent>(entity);
                AddComponent(entity, new RoundRoster
                {
                    RobotPrefab = GetEntity(authoring.RoundRobotPrefab, TransformUsageFlags.Dynamic),
                    MaxElixir = balance.MaxElixir,
                    ElixirPerSecond = balance.ElixirPerSecond,
                    CodingElixir = Mathf.Max(0, balance.CodingElixir),
                    InitialElixir = Mathf.Min(balance.InitialElixir, balance.MaxElixir),
                    DeploymentRotationDegreesPerSecond = Mathf.Max(0, balance.DeploymentRotationDegreesPerSecond)
                });
                var roster = AddBuffer<RobotRosterEntry>(entity);
                AddRobot(authoring.RoundRobotPrefab);
                AddRobot(authoring.Turtle);
                AddRobot(authoring.Healer);
                AddRobot(authoring.Ram);
                AddRobot(authoring.Push);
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

                void AddRobot(GameObject prefab)
                {
                    var robot = GetComponent<RobotBodyAuthoring>(prefab);
                    var profile = BalanceConfig.Read<RobotBalance>(this, robot.Config);
                    var tutorial = authoring.TutorialRobots[roster.Length];
                    roster.Add(new RobotRosterEntry
                    {
                        Prefab = GetEntity(prefab, TransformUsageFlags.Dynamic),
                        TutorialPrefab = GetEntity(tutorial, TransformUsageFlags.Dynamic),
                        Cost = Mathf.Max(0, profile.Cost)
                    });
                }
            }
        }
    }
}
