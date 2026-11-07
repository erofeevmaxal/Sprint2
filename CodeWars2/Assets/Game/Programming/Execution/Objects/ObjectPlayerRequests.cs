using Sprint2.Arena.Cells;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    public sealed partial class ObjectProgramContext
    {
        private object ReadAnswer(ProgramNode expression, PlayerRequestKind kind)
        {
            var input = manager.HasComponent<PlayerProgramInput>(executor)
                ? manager.GetComponentData<PlayerProgramInput>(executor) : default;
            object result = execution.Request.Read(expression, kind, now, requestCooldown, input, ValidateAnswer);
            execution.CanRequest = now >= execution.Request.ReadyAt;
            return result;
        }

        private object ValidateAnswer(PlayerProgramInput input)
        {
            manager.SetComponentData(executor, new PlayerProgramInput());
            if (input.Kind == PlayerRequestKind.Object)
                return ResolveId(input.ObjectId) == Entity.Null ? null : (object)new ObjectToken(input.ObjectId);
            return ArenaFieldGeometry.Contains(manager, input.Point)
                ? new PositionValue(input.Point.x, input.Point.y) : (object)null;
        }
    }
}
