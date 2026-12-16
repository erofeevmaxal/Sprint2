using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Training;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private int2 PointerCell(Rect arena, Camera camera)
        {
            var uv = new Vector3((pointer.x - arena.xMin) / arena.width,
                (arena.yMax - pointer.y) / arena.height, -camera.transform.position.z);
            var position = camera.ViewportToWorldPoint(uv);
            return CellCoordinates.FromPosition(new float2(position.x, position.y));
        }

        private static int PlacementPlayer(int localPlayer, DeploymentClearance clearance, int2 cell)
        {
            if (!SoloSession.ControlsBothTeams) return localPlayer;
            return clearance.OwnerAt(cell) switch
            {
                TerritoryOwner.Blue => 0,
                TerritoryOwner.Red => 1,
                _ => -1
            };
        }

        private float PlacementAngle(int localPlayer, int player) => robotDragClockwiseDegrees +
            DeploymentSystem.DefaultClockwiseDegrees(player) - DeploymentSystem.DefaultClockwiseDegrees(localPlayer);

        private float DrawPlacementPreview(Rect arena, Camera camera, int localPlayer, RobotRosterEntry entry,
            float blueElixir, float redElixir)
        {
            var system = world.GetExistingSystemManaged<DeploymentSystem>();
            var clearance = system.ReadClearance();
            var coordinate = PointerCell(arena, camera);
            int player = PlacementPlayer(localPlayer, clearance, coordinate);
            var owner = player == 0 ? TerritoryOwner.Blue : player == 1 ? TerritoryOwner.Red : TerritoryOwner.Neutral;
            float radius = system.Radius(entry.Prefab);
            bool guided = TrainingSession.Guided;
            bool valid = clearance.CheckPlacement(owner, coordinate, radius, !guided) == PlacementCellStatus.Open
                && (player == 0 ? blueElixir : redElixir) >= entry.Cost;
            var rejected = new Color(1, 0.39f, 0.32f);
            int extent = guided ? 0 : DeploymentClearance.PaintExtent(radius);

            GUI.BeginGroup(arena);
            for (int y = -extent; y <= extent; y++)
            for (int x = -extent; x <= extent; x++)
            {
                var offset = new int2(x, y);
                if (!DeploymentClearance.RequiresPaint(offset, radius)) continue;
                var cell = coordinate + offset;
                var status = clearance.CheckPaint(cell, owner);
                bool center = x == 0 && y == 0;
                if (!center && status == PlacementCellStatus.Blocked) continue;
                var color = status == PlacementCellStatus.Open ? Accepted : rejected;
                if (center) color = valid ? Accepted : rejected;
                var lower = camera.WorldToViewportPoint(new Vector3(cell.x, cell.y));
                var upper = camera.WorldToViewportPoint(new Vector3(cell.x + 1, cell.y + 1));
                var tile = Rect.MinMaxRect(lower.x * arena.width, (1 - upper.y) * arena.height,
                    upper.x * arena.width, (1 - lower.y) * arena.height);
                tile = Inset(tile, 1);
                color.a = center ? 0.72f : 0.48f;
                GUI.DrawTexture(tile, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 2, 1);
            }
            GUI.EndGroup();
            return player < 0 ? robotDragClockwiseDegrees : PlacementAngle(localPlayer, player);
        }
    }
}
