using Sprint2.Arena.Cells;
using Sprint2.Robots;
using Sprint2.WorldObjects.Walls;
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
            foreach (var pose in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<RobotIdentity>())
                clearance.AddRobot(pose.ValueRO.Position.xy);

            foreach (var (pose, collider) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<PhysicsCollider>>()
                         .WithAll<WallShapeTriangle>())
                clearance.AddObstacle(pose.ValueRO, collider.ValueRO);
            return clearance;
        }

        internal PlacementCellStatus CheckPlacementCell(int player, int2 coordinate)
        {
            var color = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                if (!cell.ValueRO.Coordinate.Equals(coordinate)) continue;
                if (cell.ValueRO.Blocked) return PlacementCellStatus.Blocked;
                if (owner.ValueRO.Value != color) return PlacementCellStatus.WrongOwner;
                return ReadClearance().Check(CellCoordinates.Center(coordinate));
            }
            return PlacementCellStatus.Outside;
        }
    }
}
