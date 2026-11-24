using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Zones;
using Sprint2.Equipment;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Cannon;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Discs;
using Sprint2.WorldObjects.LaserCannon;
using Sprint2.WorldObjects.Mortar;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    internal sealed class SessionWorldSnapshot : IComponentData
    {
        internal int RoundNumber;
        internal readonly HashSet<Entity> InitialWalls = new();
        private readonly IComponentSnapshot[] components =
        {
            new ComponentSnapshot<LocalTransform>(),
            new ComponentSnapshot<PhysicsVelocity>(),
            new ComponentSnapshot<PhysicsCollider>(),
            new ComponentSnapshot<ColorAffiliation>(),
            new ComponentSnapshot<ObjectReferenceId>(),
            new ComponentSnapshot<CellOwner>(),
            new ComponentSnapshot<BuildingZone>(),
            new ComponentSnapshot<WallPaint>(),
            new ComponentSnapshot<ModulePickup>(),
            new ComponentSnapshot<CannonLauncher>(),
            new ComponentSnapshot<LaserLauncher>(),
            new ComponentSnapshot<DiscLauncher>(),
            new ComponentSnapshot<MortarLauncher>(),
            new ComponentSnapshot<RobotEquipment>(),
            new ComponentSnapshot<RobotPaint>(),
            new ComponentSnapshot<CombatHealth>(),
            new ComponentSnapshot<RobotWeapon>()
        };

        internal void Capture(EntityManager manager)
        {
            bool first = RoundNumber == 0;
            foreach (var component in components) component.Capture(manager, !first);
            if (!first) return;
            using var walls = manager.CreateEntityQuery(typeof(Wall));
            using var entities = walls.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities) InitialWalls.Add(entity);
        }

        internal void Restore(EntityManager manager)
        {
            foreach (var component in components) component.Restore(manager);
            using var robots = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(CollectedUpgrade));
            using var entities = robots.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities) manager.GetBuffer<CollectedUpgrade>(entity).Clear();
        }
    }
}
