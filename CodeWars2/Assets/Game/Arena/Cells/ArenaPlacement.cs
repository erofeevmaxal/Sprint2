using Sprint2.WorldObjects;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Arena.Cells
{
    public static class ArenaPlacement
    {
        public static bool IsBuilding(WorldObjectType type)
            => type == WorldObjectType.StationaryPoi || type == WorldObjectType.PlayerBase;

        public static int Side(WorldObjectType type) => IsBuilding(type) ? CellCoordinates.BuildingSide : 1;

        public static Vector3 Snap(Vector3 position, int sideCells)
        {
            float2 snapped = CellCoordinates.Snap(new float2(position.x, position.y), sideCells);
            return new Vector3(snapped.x, snapped.y, position.z);
        }

        public static void SnapInScene(Transform transform, int sideCells, float depth = 0)
        {
            if (Application.isPlaying || !transform.gameObject.scene.IsValid()) return;
            var position = Snap(transform.position, sideCells);
            position.z = depth;
            if (transform.position != position) transform.position = position;
        }
    }
}
