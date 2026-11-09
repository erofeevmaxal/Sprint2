using Sprint2.Equipment;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public static class ObjectCommandActions
    {
        public static void Assign(VariableCommand command, ObjectProgramContext context, ProgramExecution execution)
        {
            var value = context.Evaluate(command.Value);
            if (command.DeclaredType == null)
            {
                if (!execution.Variables.TryGetValue(command.Name, out var previous) || previous.GetType() != value.GetType())
                    throw new ProgramEvaluationException(command.SourceBlockId, "Присваивание требует существующую переменную того же типа.");
            }
            else
            {
                bool valid = command.DeclaredType switch
                {
                    "Entity" or "Object" => value is ObjectToken,
                    "Int" => value is int,
                    "Bool" => value is bool,
                    "Position" => value is PositionValue,
                    "Area" => value is MapReference,
                    "ObjectList" => value is ObjectToken[],
                    "Team" => value is TeamColor,
                    "ObjectKind" => value is ObjectKind,
                    "AbilityKind" => value is AbilityKind,
                    "BuildingKind" => value is BuildingKind,
                    _ => false
                };
                if (!valid) throw new ProgramEvaluationException(command.SourceBlockId, "Тип значения не совпадает с типом переменной.");
            }
            execution.Variables[command.Name] = value;
        }

        public static bool MoveTo(EntityManager manager, Entity executor, MoveToObjectCommand command,
            ObjectProgramContext context, ProgramExecution execution)
        {
            var target = context.Resolve(command.Target);
            if (target == Entity.Null)
            {
                execution.LastActionResult = "Объект не найден";
                execution.LastActionSucceeded = false;
                return false;
            }
            manager.SetComponentData(executor, new NavigateIntent
            {
                Target = target,
                StopDistance = command.Chase
                    ? ChaseDistance(manager, manager.GetComponentData<ProgramExecutor>(executor).Robot, target)
                    : math.max(0, ProgramExpressionEvaluator.Number(command.StopDistance, context)),
                AvoidObstacles = command.AvoidObstacles,
                Chase = command.Chase
            });
            manager.SetComponentEnabled<NavigateIntent>(executor, true);
            manager.GetComponentObject<RobotRoute>(executor).Clear();
            return true;
        }

        private static float ChaseDistance(EntityManager manager, Entity robot, Entity target)
        {
            if (manager.HasComponent<ModulePickup>(target))
                return 0.85f * manager.GetComponentData<ModulePickup>(target).Radius;

            return Radius(manager, robot) + Radius(manager, target) + 0.2f;
        }

        private static float Radius(EntityManager manager, Entity entity)
        {
            if (manager.HasComponent<PhysicsCollider>(entity))
            {
                var collider = manager.GetComponentData<PhysicsCollider>(entity).Value;
                if (collider.IsCreated)
                    return math.cmax(collider.Value.CalculateAabb().Extents.xy) * 0.5f
                        * manager.GetComponentData<LocalTransform>(entity).Scale;
            }
            return 0.25f;
        }
    }
}
