using System;
using System.Collections.Generic;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Tutorial
{
    public sealed class TutorialPracticeReader : IDisposable
    {
        private readonly List<PracticeRobotSample> robots = new();
        private World world;
        private EntityQuery matchQuery;
        private EntityQuery robotsQuery;

        // The list belongs to this reader and is reused. Consume each frame before the next Read.
        public PracticeFrame Read()
        {
            robots.Clear();
            var frame = new PracticeFrame { Robots = robots };
            if (!Connect() || !matchQuery.TryGetSingleton<MatchState>(out var match)) return frame;

            var manager = world.EntityManager;
            int player = matchQuery.GetSingleton<LocalMatchSettings>().Player;
            frame.Ready = true;
            frame.Running = match.Running;
            frame.Finished = match.Finished;
            frame.Round = match.RoundNumber;
            frame.Time = world.Time.ElapsedTime;
            using var entities = robotsQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                if (manager.GetComponentData<RobotIdentity>(entity).Player != player) continue;
                robots.Add(ReadRobot(manager, entity));
            }
            return frame;
        }

        private static PracticeRobotSample ReadRobot(EntityManager manager, Entity entity)
        {
            var executor = manager.GetComponentData<ProgramExecutor>(entity);
            var execution = manager.GetComponentObject<ProgramExecution>(entity);
            var attack = manager.GetComponentData<RobotAttack>(entity);
            var pose = manager.GetComponentData<LocalTransform>(entity);
            var progress = manager.GetComponentData<ActionProgress>(entity);
            var health = manager.GetComponentData<CombatHealth>(entity);
            var kind = TutorialPracticeProgram.Match(execution.Program, out string moveId,
                out string turnId, out string waitId);
            bool initial = execution.Program != null && execution.CurrentState == execution.Program.InitialState.Name;
            bool defaultState = execution.Program != null && execution.CurrentState == execution.Program.DefaultState.Name;
            var right = math.rotate(pose.Rotation, new float3(1, 0, 0));
            return new PracticeRobotSample
            {
                RobotKey = ((long)(uint)entity.Version << 32) | (uint)entity.Index,
                Program = execution.Program,
                ProgramSlot = executor.ProgramSlot,
                ProgramKind = kind,
                IsCommon = attack.Kind == RobotKind.Common,
                Position = new Vector2(pose.Position.x, pose.Position.y),
                Heading = math.degrees(math.atan2(right.y, right.x)),
                AttackReadyAt = attack.ReadyAt,
                Stamina = attack.Stamina,
                MaxStamina = attack.MaxStamina,
                BlockId = execution.SourceBlockId,
                State = execution.CurrentState,
                Warning = execution.Warning,
                Collided = progress.Collided,
                Moving = manager.IsComponentEnabled<MoveIntent>(entity),
                Turning = manager.IsComponentEnabled<TurnIntent>(entity),
                OnEnemyTerritory = health.OnEnemyTerritory,
                InDefaultState = defaultState,
                IsMoveStep = initial && moveId != null && execution.SourceBlockId == moveId,
                IsTurnStep = initial && turnId != null && execution.SourceBlockId == turnId,
                IsWaitStep = defaultState && waitId != null && execution.SourceBlockId == waitId
            };
        }

        private bool Connect()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current != world)
            {
                Disconnect();
                if (current == null || !current.IsCreated) return false;
                world = current;
                matchQuery = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings));
                robotsQuery = world.EntityManager.CreateEntityQuery(typeof(RobotIdentity), typeof(ProgramExecutor),
                    typeof(ProgramExecution), typeof(RobotAttack), typeof(LocalTransform), typeof(ActionProgress), typeof(CombatHealth));
            }
            return world != null && world.IsCreated;
        }

        public void Dispose()
        {
            Disconnect();
            robots.Clear();
        }

        private void Disconnect()
        {
            if (world != null && world.IsCreated)
            {
                matchQuery.Dispose();
                robotsQuery.Dispose();
            }
            world = null;
        }
    }
}
