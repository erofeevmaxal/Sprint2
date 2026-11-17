using System;
using Sprint2.Match;
using Sprint2.Presentation.Robots;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class PrepareRoundFlow
{
    private const string Folder = "Assets/Game/Match/Prefabs/";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        PrepareRobot();
        PrepareViews();
        PrepareTabs();
        PrepareControls();
        AssetDatabase.SaveAssets();
        return "Round prefab, roster views, program tab prefab and surrender button saved.";
    }

    private static void PrepareRobot()
    {
        var root = PrefabUtility.LoadPrefabContents(Folder + "RobotBody.prefab");
        try
        {
            var executor = root.GetComponent<ProgramExecutorAuthoring>();
            if (executor == null) executor = root.AddComponent<ProgramExecutorAuthoring>();
            executor.Robot = root.GetComponent<RobotBodyAuthoring>();
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "RoundRobot.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        root = PrefabUtility.LoadPrefabContents(Folder + "MatchState.prefab");
        try
        {
            root.GetComponent<MatchAuthoring>().RoundRobotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "RoundRobot.prefab");
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "MatchState.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void PrepareViews()
    {
        const string path = "Assets/Game/Arena/Assets/PlayerBases.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var template = root.GetComponentInChildren<RobotEntityView>();
            var copy = UnityEngine.Object.Instantiate(template.gameObject);
            try { PrefabUtility.SaveAsPrefabAsset(copy, Folder + "RoundRobotView.prefab"); }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
            var roster = root.GetComponent<RoundRobotViews>();
            if (roster == null) roster = root.AddComponent<RoundRobotViews>();
            roster.RobotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "RoundRobotView.prefab").GetComponent<RobotEntityView>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void PrepareTabs()
    {
        const string path = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var editor = root.GetComponent<NativeProgrammingEditor>();
            var copy = UnityEngine.Object.Instantiate(editor.UnitButtons[0].gameObject);
            try { PrefabUtility.SaveAsPrefabAsset(copy, Folder + "RobotProgramTab.prefab"); }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
            editor.UnitButtonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "RobotProgramTab.prefab").GetComponent<Button>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void PrepareControls()
    {
        const string path = "Assets/Game/Prefabs/ProgrammingShell.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var controls = root.GetComponent<MatchControlsView>();
            if (controls.SurrenderButton == null)
            {
                var button = UnityEngine.Object.Instantiate(controls.ReadyButton, controls.ReadyButton.transform.parent);
                button.name = "Surrender";
                button.GetComponentInChildren<Text>().text = "Сдаться";
                var rect = (RectTransform)button.transform;
                rect.anchoredPosition += new Vector2(-112, 0);
                controls.SurrenderButton = button;
                button.gameObject.SetActive(false);
            }
            controls.Status.rectTransform.offsetMax = new Vector2(-592, 0);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
