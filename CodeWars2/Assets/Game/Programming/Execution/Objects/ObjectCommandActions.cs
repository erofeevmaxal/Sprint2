using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.MovablePOI;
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
                    "Entity" => value is ObjectToken,
                    "Int" => value is int,
                    "Bool" => value is bool,
                    "Position" => value is PositionValue,
                    _ => false
                };
                if (!valid) throw new ProgramEvaluationException(command.SourceBlockId, "Тип значения не совпадает с типом переменной.");
            }
            execution.Variables[command.Name] = value;
        }

        public static void Launch(EntityManager manager, Entity robot, LaunchObjectCommand command,
            ObjectProgramContext context, ProgramExecution execution)
        {
            var target = context.Resolve(command.Target, true);
            execution.LastActionResult = "Объект недоступен";
            execution.LastActionSucceeded = false;
            if (target == Entity.Null || !manager.HasComponent<MovablePainter>(target) || !context.CanControl(target)) return;
            var painter = manager.GetComponentData<MovablePainter>(target);
            if (math.distance(manager.GetComponentData<LocalTransform>(robot).Position.xy,
                manager.GetComponentData<LocalTransform>(target).Position.xy) > painter.CommandRadius) return;

            float angle = math.radians(ProgramExpressionEvaluator.Number(command.Angle, context) % 360);
            float force = math.clamp(ProgramExpressionEvaluator.Number(command.Force, context), 0, 100) / 100f;
            var velocity = manager.GetComponentData<PhysicsVelocity>(target);
            velocity.Linear += new float3(math.sin(angle), math.cos(angle), 0) * (force * painter.MaximumImpulse);
            manager.SetComponentData(target, velocity);
            execution.LastActionResult = "Запущен";
            execution.LastActionSucceeded = true;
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
                StopDistance = math.max(0, ProgramExpressionEvaluator.Number(command.StopDistance, context)),
                AvoidObstacles = command.AvoidObstacles
            });
            manager.SetComponentEnabled<NavigateIntent>(executor, true);
            manager.GetComponentObject<RobotRoute>(executor).Clear();
            return true;
        }
    }
}
