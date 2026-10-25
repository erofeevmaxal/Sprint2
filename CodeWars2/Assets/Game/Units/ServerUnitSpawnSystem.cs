using Sprint2.Lobby;
using Sprint2.Flags;
using Sprint2.Match;
using Sprint2.Players;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;

namespace Sprint2.Units
{
    [DisableAutoCreation]
    public partial struct ServerUnitSpawnSystem : ISystem
    {
        private int round;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<MatchState>();
            state.RequireForUpdate<SpawnPoint>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (match.Round == 0 || match.Round == round) return;
            var lobby = SystemAPI.GetSingleton<LobbyState>();
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (point, spawned, entity) in SystemAPI.Query<RefRO<SpawnPoint>,
                         RefRO<SpawnedUnit>>().WithEntityAccess())
            {
                var spawn = point.ValueRO;
                var unit = spawned.ValueRO.Value;
                if (unit == Entity.Null)
                {
                    unit = commands.Instantiate(spawn.Prefab);
                    commands.SetComponent(entity, new SpawnedUnit { Value = unit });
                }

                int owner = spawn.Slot == 0 ? lobby.FirstPlayerId : lobby.SecondPlayerId;
                commands.SetComponent(unit, new GhostOwner { NetworkId = owner });
                commands.SetComponent(unit, new UnitState { Owner = owner, Index = spawn.Index, Attached = true });
                var transform = state.EntityManager.GetComponentData<LocalTransform>(spawn.Prefab);
                transform.Position = spawn.Position;
                transform.Rotation = spawn.Rotation;
                commands.SetComponent(unit, transform);
                if (state.EntityManager.HasComponent<FlagState>(spawn.Prefab))
                    commands.SetComponent(unit, new FlagState { Team = spawn.Slot, Home = spawn.Position });
                float shade = 0.65f + math.max(0, spawn.Index) * 0.15f;
                commands.SetComponent(unit, new PlayerColor
                {
                    Value = spawn.Slot == 0 ? new float4(0.15f, shade, 1, 1) : new float4(1, shade * 0.6f, 0.18f, 1)
                });
            }

            commands.Playback(state.EntityManager);
            round = match.Round;
        }
    }
}
