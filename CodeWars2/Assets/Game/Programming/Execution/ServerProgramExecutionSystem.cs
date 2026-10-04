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
            var manager = state.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(LocalTransform), typeof(UnitState), typeof(UnitMotion));
            using var entities = query.ToEntityArray(Allocator.Temp);

            // Finish all existing motions before any program reserves the next cells.
            foreach (var entity in entities)
            {
                var motion = manager.GetComponentData<UnitMotion>(entity);
                if (motion.Round != match.Round)
                {
                    manager.SetComponentData(entity, new UnitMotion { Round = match.Round });
                    continue;
                }
                if (!motion.Active) continue;
                var transform = manager.GetComponentData<LocalTransform>(entity);
                motion.Progress = math.min(1, motion.Progress + SystemAPI.Time.DeltaTime / WaitCommand.Duration);
                transform.Position = math.lerp(motion.From, motion.To, motion.Progress);
                transform.Rotation = math.slerp(motion.FromRotation, motion.ToRotation, motion.Progress);
                motion.Active = motion.Progress < 1;
                manager.SetComponentData(entity, transform);
                manager.SetComponentData(entity, motion);
            }

            foreach (var entity in entities)
                if (manager.HasComponent<UnitProgram>(entity))
                    ProgramMachine.Execute(manager, entity, entities, step, match.Round);
        }
    }
}
