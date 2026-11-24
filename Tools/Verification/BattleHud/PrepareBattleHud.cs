using System;
using System.Linq;
using Sprint2.Editor;
using Sprint2.Presentation.Robots;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class PrepareBattleHud
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
        const string path = "Assets/Game/Prefabs/ProgrammingShell.prefab";
        var shell = PrefabUtility.LoadPrefabContents(path);
        try
        {
            TerritoryScoreAssets.Apply(shell);
            var panel = shell.GetComponent<MatchViewLayout>().SimulationPanel;
            var viewport = (RectTransform)panel.Find("ArenaViewport");
            var image = viewport.Find("ArenaImage").GetComponent<RawImage>();
            if (image.GetComponent<AspectRatioFitter>() != null || viewport.offsetMax != Vector2.zero ||
                image.rectTransform.anchorMax != Vector2.one) throw new Exception("Viewport must fill its panel.");
            var hand = shell.GetComponent<MatchControlsView>().RobotPortraits;
            var bodies = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Match/Prefabs/RoundRobotView.prefab")
                .GetComponent<RobotEntityView>().Bodies;
            if (hand.Length != 5 || !hand.SequenceEqual(bodies.Select(sprite => sprite.texture)))
                throw new Exception("Hand and world sprites must match.");
            PrefabUtility.SaveAsPrefabAsset(shell, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(shell); }
        RoundResultsAssets.Apply();
        AssetDatabase.SaveAssets();
        return "Saved battle HUD and results. Verified five portraits and full viewport in Edit Mode.";
    }
}
