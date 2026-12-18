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

        internal DeploymentClearance ReadClearance() => ReadObstacles(Entity.Null);

        internal DeploymentClearance ReadObstacles(Entity ignore)
        {
            clearance.Clear();
            if (ignore == Entity.Null)
                foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
                    clearance.AddCell(cell.ValueRO, owner.ValueRO.Value);

            foreach (var (pose, entity) in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<RobotIdentity>().WithEntityAccess())
                if (entity != ignore) clearance.AddRobot(pose.ValueRO.Position.xy, Radius(entity));

            // A static perimeter may have no LocalTransform after baking.
            foreach (var triangles in SystemAPI.Query<DynamicBuffer<ArenaWallTriangle>>().WithAll<ArenaSurface>())
                foreach (var triangle in triangles)
                    clearance.AddEdge(triangle);

            foreach (var (pose, collider) in SystemAPI.Query<RefRO<LocalTransform>, RefRO<PhysicsCollider>>()
                         .WithAny<ArenaWallTriangle, StartingTerritory>().WithNone<ArenaSurface>())
                clearance.AddObstacle(pose.ValueRO, collider.ValueRO);
            return clearance;
        }

        internal float Radius(Entity body) => EntityManager.HasComponent<RobotMotion>(body)
            ? EntityManager.GetComponentData<RobotMotion>(body).Radius : DeploymentClearance.DefaultRadius;

        internal PlacementCellStatus CheckPlacementCell(int player, int2 coordinate, Entity prefab = default)
        {
            var color = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            return ReadClearance().CheckPlacement(color, coordinate, Radius(prefab), !Training.TrainingSession.Guided);
        }
    }
}
