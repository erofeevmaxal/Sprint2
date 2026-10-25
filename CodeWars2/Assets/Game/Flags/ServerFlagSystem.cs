using Sprint2.Board;
using Sprint2.Lobby;
using Sprint2.Match;
using Sprint2.Programming;
using Sprint2.Programming.Commands;
using Sprint2.Units;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Flags
{
    [DisableAutoCreation]
    public partial struct ServerFlagSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<MatchState>();
            state.RequireForUpdate<LobbyState>();
            state.RequireForUpdate<BoardSettings>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (match.Phase != MatchPhase.Simulation) return;

            var manager = state.EntityManager;
            var lobby = SystemAPI.GetSingleton<LobbyState>();
            float step = SystemAPI.GetSingleton<BoardSettings>().TileStep;
            using var flagQuery = manager.CreateEntityQuery(typeof(FlagState), typeof(LocalTransform));
            using var flags = flagQuery.ToEntityArray(Allocator.Temp);
            using var unitQuery = manager.CreateEntityQuery(typeof(UnitState), typeof(UnitProgram), typeof(LocalTransform));
            using var units = unitQuery.ToEntityArray(Allocator.Temp);

            foreach (var entity in flags)
            {
                var flag = manager.GetComponentData<FlagState>(entity);
                var transform = manager.GetComponentData<LocalTransform>(entity);
                int owner = flag.Team == 0 ? lobby.FirstPlayerId : lobby.SecondPlayerId;

                if (flag.Carrier == Entity.Null)
                {
                    foreach (var unit in units)
                    {
                        if (manager.GetComponentData<UnitState>(unit).Owner == owner || unit == flag.DroppedBy) continue;
                        var position = manager.GetComponentData<LocalTransform>(unit).Position;
                        // Pick up on arrival at the cell centre, never halfway through a move.
                        if (math.distancesq(position.xz, transform.Position.xz) > 0.0001f) continue;
                        flag.Carrier = unit;
                        flag.DroppedBy = Entity.Null;
                        break;
                    }

                    if (flag.DroppedBy != Entity.Null && math.distancesq(
                        manager.GetComponentData<LocalTransform>(flag.DroppedBy).Position.xz,
                        transform.Position.xz) > step * step * 0.25f)
                        flag.DroppedBy = Entity.Null;
                }

                if (flag.Carrier != Entity.Null)
                {
                    var position = manager.GetComponentData<LocalTransform>(flag.Carrier).Position;
                    transform.Position = position + new float3(0, 0.9f, 0);
                    foreach (var homeEntity in flags)
                    {
                        var home = manager.GetComponentData<FlagState>(homeEntity);
                        if (home.Team == flag.Team || math.distancesq(position.xz, home.Home.xz) > 0.0001f) continue;
                        MatchRules.FinishRound(ref match, home.Team + 1, true);
                        break;
                    }
                }

                manager.SetComponentData(entity, flag);
                manager.SetComponentData(entity, transform);
                if (match.Phase != MatchPhase.Simulation) break;
            }

            SystemAPI.SetSingleton(match);
        }
    }
}
