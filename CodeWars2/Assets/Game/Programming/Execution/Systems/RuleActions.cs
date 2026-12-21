using Sprint2.Arena.Cells;
using Sprint2.Programming.Rules;
using Sprint2.Programming.Model.Commands;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch RunAction(RuleAction action, ProgramExecution execution, Entity entity, Entity robot, double now)
        {
            var block = action.Block;
            if (block.Kind == BlockKind.Shoot && block.OnlyIfEnoughPaint && double.IsNaN(execution.PushStarted) &&
                !EntityManager.GetComponentData<RobotAttack>(robot).HasEnoughPaint)
            {
                Result(execution, false, "Недостаточно краски для выстрела");
                return Dispatch.Continue;
            }

            switch (block.Kind)
            {
                case BlockKind.Stop:
                    Halt(execution, entity, robot);
                    return Dispatch.Yield;
                case BlockKind.Move when block.ForwardMove:
                    execution.Destination = action;
                    EntityManager.SetComponentData(entity, new MoveIntent
                    {
                        Limit = block.WholePath ? MoveLimit.Seconds : MoveLimit.WhileCondition,
                        Amount = block.WholePath ? block.Amount : 0
                    });
                    EntityManager.SetComponentEnabled<MoveIntent>(entity, true);
                    Request(execution, entity);
                    return Dispatch.Yield;
                case BlockKind.Move when block.PathMove:
                    return FollowPath(action, execution, entity);
                case BlockKind.SendSignal:
                    Send(action, execution, robot, now);
                    return Dispatch.Yield;
                case BlockKind.Explore:
                    ExploreNext(block.Area, execution, entity, robot);
                    if (execution.Waiting) execution.Destination = action;
                    return Dispatch.Yield;
                case BlockKind.Shoot when block.Target == RuleTarget.Forward || !double.IsNaN(execution.PushStarted):
                    return Attack(execution, robot, now);
            }

            Entity target = Entity.Null;
            float2 point;
            if (block.Target == RuleTarget.Point)
            {
                var mark = action.Book.Find(block.Point);
                if (mark == null) return Dispatch.Yield;
                target = mark.Bound;
                point = mark.IsObject ? Position(target) : (float2)mark.Position;
            }
            else if (block.Target == RuleTarget.ConditionPosition)
            {
                point = execution.ConditionPosition;
            }
            else if (block.Target == RuleTarget.Signal)
            {
                target = execution.Received.Object;
                if (target != Entity.Null && !OnField(target, execution.Received.ObjectId))
                {
                    Halt(execution, entity, robot, now);
                    return Dispatch.Yield;
                }
                point = target == Entity.Null ? execution.Received.Position : Position(target);
            }
            else
            {
                bool visibleEnemy = block.Kind == BlockKind.Shoot && block.Target == RuleTarget.Enemy;
                target = block.Target == RuleTarget.Condition ? execution.ConditionTarget :
                    Nearest(robot, block.Target, visible: visibleEnemy);
                if (!EntityManager.HasComponent<LocalTransform>(target)) return Dispatch.Yield;
                point = Position(target);
            }

            var pose = EntityManager.GetComponentData<LocalTransform>(robot);
            if (block.Kind == BlockKind.Turn)
            {
                Turn(execution, entity, TurnIntentSystem.ClockwiseDegreesTo(pose.Rotation, point - pose.Position.xy));
                return Dispatch.Yield;
            }

            if (block.Kind == BlockKind.Shoot)
            {
                float angle = TurnIntentSystem.ClockwiseDegreesTo(pose.Rotation, point - pose.Position.xy);
                if (math.abs(angle) <= 3) return Attack(execution, robot, now);
                Turn(execution, entity, angle);
                return Dispatch.Retry;
            }

            float distance = block.Amount;
            if (block.FreeNearby)
            {
                if (AtDistance(pose.Position.xy, point, distance))
                {
                    EntityManager.SetComponentData(robot, new Unity.Physics.PhysicsVelocity());
                    return Dispatch.Yield;
                }
                if (now < execution.NextPlaceSearch && execution.PlaceSearch == action) return Dispatch.Yield;
                execution.PlaceSearch = action;
                execution.NextPlaceSearch = now + 0.35;
                if (ReservePlace(entity, robot, pose.Position.xy, point, distance, target))
                {
                    execution.Destination = action;
                    Request(execution, entity);
                }
                return Dispatch.Yield;
            }

            if (block.Kind == BlockKind.Retreat)
            {
                var away = pose.Position.xy - point;
                if (math.length(away) >= distance) return Dispatch.Yield;
                point += math.normalizesafe(away, new float2(0, 1)) * distance;
                distance = 0;
                target = Entity.Null;
            }

            execution.Destination = action;
            EntityManager.SetComponentData(entity, new NavigateIntent
            {
                FixedPoint = target == Entity.Null, Target = target, Point = point,
                AvoidObstacles = !block.Direct, KeepPushing = block.Direct,
                StopDistance = math.max(distance, CellNavigationTarget.StopDistance),
                TouchTarget = target != Entity.Null && distance == 0
            });
            EntityManager.SetComponentEnabled<NavigateIntent>(entity, true);
            Request(execution, entity);
            return Dispatch.Yield;
        }

        private bool KeepMoving(ProgramExecution execution, Entity robot, RuleBlock block, bool finished)
        {
            if (block.WholePath && !finished) return true;
            var line = FirstMatch(execution.RulesProgram, execution, robot, false, out var target, out _, out _);
            if (line != execution.ActiveLine) return false;
            return line?.Predicate.Kind != BlockKind.Health || block.Target != RuleTarget.Condition ||
                target == execution.ConditionTarget;
        }

        private void TrackDrive(ProgramExecution execution, Entity entity, Entity robot)
        {
            var destination = execution.Destination;
            if (destination == null) return;
            var block = destination.Block;
            if (!KeepMoving(execution, robot, block, !execution.Waiting))
            {
                CancelIntent(execution, entity, robot);
                execution.EnterState(execution.Program.DefaultState);
                return;
            }
            if (!execution.Waiting)
            {
                execution.Destination = null;
                return;
            }

            if (block.FreeNearby)
            {
                TrackPlace(execution, entity, robot);
                return;
            }
            if (block.Kind != BlockKind.Move || block.Target != RuleTarget.Point) return;
            var marker = destination.Book.Find(block.Point);
            if (marker == null)
            {
                StopMovement(execution, entity, robot);
                execution.Destination = null;
                return;
            }

            if (!marker.IsObject) UpdateDestination(execution, entity, marker);
        }

        private void UpdateDestination(ProgramExecution execution, Entity entity, Waypoint marker)
        {
            var intent = EntityManager.GetComponentData<NavigateIntent>(entity);
            if (math.all(intent.Point == (float2)marker.Position)) return;
            intent.Point = marker.Position;
            EntityManager.SetComponentData(entity, intent);
            Request(execution, entity);
        }

        // One destination per pass so the next row selection is never starved.
        private void ExploreNext(ExploreArea area, ProgramExecution execution, Entity entity, Entity robot)
        {
            var query = GetEntityQuery(ComponentType.ReadOnly<ArenaCell>(), ComponentType.ReadOnly<CellOwner>());
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            using var owners = query.ToComponentDataArray<CellOwner>(Allocator.Temp);
            bool blue = EntityManager.GetComponentData<RobotIdentity>(robot).Player == 0;
            var side = blue == (area == Rules.ExploreArea.Own) ? TerritoryOwner.Blue : TerritoryOwner.Red;
            if (cells.Length == 0) return;
            bool practice = Training.TrainingSession.Advanced;
            bool twoSides = practice && Training.TrainingCourse.Get(Training.TrainingSession.Chapter,
                Training.TrainingSession.Exercise).Task == Training.CourseTask.ScoutAll;
            float2 origin = Position(robot);
            int start = (int)(math.hash(new uint2((uint)robot.Index, ++execution.ExploreIndex)) % (uint)cells.Length);
            for (int i = 0; i < cells.Length; i++)
            {
                int index = (start + i) % cells.Length;
                var coordinate = cells[index].Coordinate;
                if (practice && !Match.TrainingArena.InScoutField(coordinate)) continue;
                // The mixed-territory practice field has one reachable station on each side.
                // Let the native explorer choose between them, excluding the station it just visited.
                if (twoSides && (!Match.TrainingArena.IsScoutStation(coordinate) ||
                    math.distancesq(origin, CellCoordinates.Center(coordinate)) < 0.8f)) continue;
                if (cells[index].Blocked || area != Rules.ExploreArea.All && owners[index].Value != side) continue;
                if (!CellNavigationTarget.TryGetPoint(cells[index].Coordinate, out var point)) continue;
                NavigatePoint(execution, entity, point, false);
                return;
            }
        }
    }
}
