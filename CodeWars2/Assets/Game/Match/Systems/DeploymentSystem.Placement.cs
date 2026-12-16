using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Robots;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    internal enum PlacementCellStatus { Open, Outside, Blocked, WrongOwner, Occupied }

    public partial class DeploymentSystem
    {
        private readonly DeploymentClearance clearance = new();

        internal DeploymentClearance ReadClearance()
        {
            clearance.Clear();
            foreach (var (pose, entity) in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<RobotIdentity>().WithEntityAccess())
                clearance.AddRobot(pose.ValueRO.Position.xy, Radius(entity));

            foreach (var (pose, collider) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<PhysicsCollider>>()
                         .WithAny<ArenaWallTriangle, StartingTerritory>())
                clearance.AddObstacle(pose.ValueRO, collider.ValueRO);
            return clearance;
        }

        private float Radius(Entity body) => EntityManager.HasComponent<RobotMotion>(body)
            ? EntityManager.GetComponentData<RobotMotion>(body).Radius : DeploymentClearance.DefaultRadius;

        internal PlacementCellStatus CheckPlacementCell(int player, int2 coordinate, Entity prefab = default)
        {
            var color = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                if (!cell.ValueRO.Coordinate.Equals(coordinate)) continue;
                if (cell.ValueRO.Blocked) return PlacementCellStatus.Blocked;
                if (owner.ValueRO.Value != color) return PlacementCellStatus.WrongOwner;
                return ReadClearance().Check(CellCoordinates.Center(coordinate), Radius(prefab));
            }
            return PlacementCellStatus.Outside;
        }
    }
}
