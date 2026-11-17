using Sprint2.Equipment;
using Sprint2.WorldObjects.Cannon;
using Sprint2.WorldObjects.LaserCannon;
using Sprint2.WorldObjects.Mortar;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class RestoreSessionWorldSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<SessionWorldSnapshot>();
        }

        protected override void OnUpdate()
        {
            var state = SystemAPI.GetSingleton<MatchState>();
            if (!state.Accumulation || !state.Finished || !SystemAPI.GetSingleton<RoundResult>().Counted
                || (!state.NextRoundRequested && !state.SurrenderRequested)) return;

            var snapshot = EntityManager.GetComponentObject<SessionWorldSnapshot>(SystemAPI.GetSingletonEntity<MatchState>());
            DestroyEffects<PaintProjectile>();
            DestroyEffects<PaintSplash>();
            DestroyEffects<LaserBeam>();
            DestroyEffects<MortarShell>();
            DestroyEffects<CannonPaintCostPopup>();
            using (var walls = EntityManager.CreateEntityQuery(typeof(Wall)))
            using (var entities = walls.ToEntityArray(Allocator.Temp))
                foreach (var entity in entities)
                    if (!snapshot.InitialWalls.Contains(entity)) EntityManager.DestroyEntity(entity);

            snapshot.Restore(EntityManager);
            // The presentation uses this timestamp to restore a previously hidden pickup.
            foreach (var pickup in SystemAPI.Query<RefRW<ModulePickup>>())
                pickup.ValueRW.CollectedAt = SystemAPI.Time.ElapsedTime + 0.001;
        }

        private void DestroyEffects<T>() where T : unmanaged, IComponentData
        {
            using var query = EntityManager.CreateEntityQuery(typeof(T));
            EntityManager.DestroyEntity(query);
        }
    }
}
