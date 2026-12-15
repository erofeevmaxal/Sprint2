using Sprint2.Balance;
using System;
using System.Linq;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Presentation.Paint;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Paint;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FieldAssetChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Cells/Assets/ArenaCells.prefab");
        var cells = prefab.GetComponentsInChildren<ArenaCellAuthoring>();
        Check(cells.Length > 0 && cells.All(cell => cell.InitialOwner ==
            (cell.Coordinate.x < 0 ? TerritoryOwner.Blue : TerritoryOwner.Red)), "Field halves have wrong owners.");

        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game" }))
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            Check(asset.GetComponentsInChildren<PaintSourceAuthoring>(true).Length == 0, "A prefab still bakes a paint source.");
        }

        bool robotHover = false;
        int robots = 0;
        foreach (var name in new[] { "Main", "Simulation", "WorldObjects" })
        {
            string path = "Assets/Game/Scenes/" + name + ".unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Check(roots.SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>(true))
                    .All(point => point.Building != BuildingKind.Base), "A base spawn point remains.");
                Check(roots.SelectMany(root => root.GetComponentsInChildren<PaintBarView>(true)).Count() == 0,
                    "An obsolete source bar remains.");
                robotHover |= roots.Any(root => root.GetComponentInChildren<Sprint2.Presentation.Simulation.MatchControlsView>(true) != null);
                foreach (var robot in roots.SelectMany(root => root.GetComponentsInChildren<RobotBodyAuthoring>(true)))
                {
                    Check(BalanceConfig.Read<RobotBalance>(robot.Config).PaintRefillPerSecond == 5, "Robot refill configuration is missing.");
                    robots++;
                }
                foreach (var cell in roots.SelectMany(root => root.GetComponentsInChildren<ArenaCellAuthoring>(true)))
                    Check(cell.InitialOwner == (cell.Coordinate.x < 0 ? TerritoryOwner.Blue : TerritoryOwner.Red),
                        "A scene override clears a cell's initial colour.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        Check(robotHover && robots == 4, "Robot paint hover or one of the four robots is missing.");
        return $"PASS: {cells.Length} coloured cells, all scene overrides checked; no bases or active source authoring; robot HUD retained and all four robots refill at 5/s.";
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}
