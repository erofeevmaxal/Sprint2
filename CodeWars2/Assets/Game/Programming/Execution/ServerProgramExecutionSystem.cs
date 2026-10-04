using Sprint2.Board;
using Sprint2.Lobby;
using Sprint2.Match;
using Sprint2.Programming.Commands;
using Sprint2.Units;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming
{
    [DisableAutoCreation]
    public partial struct ServerProgramExecutionSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<MatchState>();
            state.RequireForUpdate<BoardSettings>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (match.Phase != MatchPhase.Simulation) return;
            float step = SystemAPI.GetSingleton<BoardSettings>().TileStep;
            float limit = (BoardLayout.Width - 1) * step * 0.5f + 0.01f;
            using var query = state.EntityManager.CreateEntityQuery(typeof(UnitProgram),
                typeof(ProgramExecution), typeof(LocalTransform), typeof(UnitState));
            using var entities = query.ToEntityArray(Allocator.Temp);

            // Reserve destinations immediately, so two cubes cannot enter the same cell.
            foreach (var entity in entities)
            {
                var run = state.EntityManager.GetComponentData<ProgramExecution>(entity);
                var transform = state.EntityManager.GetComponentData<LocalTransform>(entity);
                if (run.Round != match.Round)
                    run = new ProgramExecution { Round = match.Round };
                var code = state.EntityManager.GetComponentData<UnitProgram>(entity).Code;
                if (run.Cursor >= code.Length) continue;

                if (run.Progress == 0)
                {
                    run.From = run.To = transform.Position;
                    run.FromRotation = run.ToRotation = transform.Rotation;
                    byte command = code[run.Cursor];
                    if (command == (byte)'F')
                    {
                        run.To = MoveForwardCommand.Target(run.From, transform.Rotation, step);
                        bool blocked = math.abs(run.To.x) > limit || math.abs(run.To.z) > limit;
                        foreach (var other in entities)
                        {
                            if (other == entity) continue;
                            var otherTransform = state.EntityManager.GetComponentData<LocalTransform>(other);
                            var otherRun = state.EntityManager.GetComponentData<ProgramExecution>(other);
                            if (math.distance(run.To, otherTransform.Position) < step * 0.9f ||
                                (otherRun.Round == match.Round && otherRun.Progress > 0 &&
                                 math.distance(run.To, otherRun.To) < step * 0.9f)) blocked = true;
                        }
                        if (blocked) continue;
                    }
                    else if (command == (byte)'L' || command == (byte)'R')
                        run.ToRotation = TurnCommand.Target(transform.Rotation, command == (byte)'R');
                }

                run.Progress = math.min(1, run.Progress + SystemAPI.Time.DeltaTime / WaitCommand.Duration);
                transform.Position = math.lerp(run.From, run.To, run.Progress);
                transform.Rotation = math.slerp(run.FromRotation, run.ToRotation, run.Progress);
                if (run.Progress >= 1)
                {
                    run.Cursor++;
                    run.Progress = 0;
                }
                state.EntityManager.SetComponentData(entity, transform);
                state.EntityManager.SetComponentData(entity, run);
            }
        }
    }
}
