using Sprint2.Programming.Commands;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming
{
    internal partial struct ProgramMachine
    {
        private void ExecuteAction(ProgramOp op)
        {
            var transform = manager.GetComponentData<LocalTransform>(self);
            var rotation = transform.Rotation;
            int2 direction = int2.zero;
            switch (op)
            {
                case ProgramOp.Forward:
                    float3 forward = math.forward(rotation);
                    direction = GridCoordinates.Direction(new int2((int)math.round(forward.x), (int)math.round(forward.z)));
                    break;
                case ProgramOp.Left: rotation = TurnCommand.Target(rotation, false); break;
                case ProgramOp.Right: rotation = TurnCommand.Target(rotation, true); break;
                case ProgramOp.Wait: break;
                case ProgramOp.Move:
                    direction = GridCoordinates.Direction(Pop(ProgramType.Position).Position.Coordinates);
                    break;
                case ProgramOp.TurnTo:
                    int2 delta = GridCoordinates.Direction(Pop(ProgramType.Position).Position.Coordinates - Cell(self).Coordinates);
                    if (math.any(delta != 0)) rotation = quaternion.LookRotationSafe(new float3(delta.x, 0, delta.y), math.up());
                    break;
                default: Fail("Неизвестная команда."); break;
            }

            if (math.any(direction != 0)) UnitMovement.TryMove(manager, self, entities, direction, step, run.Round);
            else UnitMovement.Begin(manager, self, transform.Position, rotation, run.Round);
        }
    }
}
