using Sprint2.Programming.Rules;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch FollowPath(RuleAction action, ProgramExecution execution, Entity entity)
        {
            var block = action.Block;
            var path = action.Book.Find(block.Point);
            if (path == null) return Dispatch.Yield;

            execution.NextVertex.TryGetValue(action, out int index);
            if (execution.Path == action)
            {
                execution.Path = null;
                if (execution.LastActionSucceeded)
                {
                    int count = block.End == 0 ? path.Vertices.Count : 2;
                    index = (index + 1) % count;
                    execution.NextVertex[action] = index;
                    if (index == 0) return Dispatch.Continue;
                }
            }

            // Two-marker routes are still used by saved drafts and the guided exercises.
            var vertex = block.End == 0 ? path.Vertices[index] :
                new RouteVertex { Marker = index == 0 ? block.Point : block.End };
            var mark = action.Book.Find(vertex.Marker);
            if (vertex.Marker != 0 && mark == null) return Dispatch.Yield;
            var target = mark?.Bound ?? Entity.Null;
            execution.Path = action;
            EntityManager.SetComponentData(entity, new NavigateIntent
            {
                Point = (float2)(mark?.Position ?? vertex.Position),
                FixedPoint = target == Entity.Null, Target = target, TouchTarget = target != Entity.Null,
                StopDistance = CellNavigationTarget.StopDistance, AvoidObstacles = true
            });
            EntityManager.SetComponentEnabled<NavigateIntent>(entity, true);
            Request(execution, entity);
            return Dispatch.Retry;
        }

        private void TrackPath(ProgramExecution execution, Entity entity, Entity robot)
        {
            var action = execution.Path;
            bool valid = execution.ActiveLine.ValidAction(action.Block, action.Book);
            execution.NextVertex.TryGetValue(action, out int index);
            int count = !valid ? 0 : action.Block.End == 0 ? action.Book.Find(action.Block.Point).Vertices.Count : 2;
            bool finished = !execution.Waiting && execution.LastActionSucceeded && index + 1 == count;
            if (valid && (action.Block.WholePath && !finished ||
                FirstMatch(execution.RulesProgram, execution, robot, false, out _, out _, out _) == execution.ActiveLine))
            {
                if (!execution.Waiting) return;
                var block = action.Block;
                int id = block.End == 0 ? action.Book.Find(block.Point).Vertices[index].Marker
                    : index == 0 ? block.Point : block.End;
                if (action.Book.Find(id) is { IsObject: false } point)
                    UpdateDestination(execution, entity, point);
                return;
            }

            if (valid && !execution.Waiting && execution.LastActionSucceeded)
                execution.NextVertex[action] = (index + 1) % count;

            CancelIntent(execution, entity, robot);
            execution.EnterState(execution.Program.DefaultState);
        }
    }
}
