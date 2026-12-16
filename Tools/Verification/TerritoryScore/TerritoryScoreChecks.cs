using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Results;
using Sprint2.Programming;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TerritoryScoreChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        using var world = new World("TerritoryScore checks");
        var em = world.EntityManager;
        var match = em.CreateEntity(typeof(MatchState), typeof(RoundResult));
        em.AddBuffer<ScoredCell>(match);
        em.SetComponentData(match, new MatchState { Running = true, ScoreIntervalSeconds = 8 });
        world.SetTime(new Unity.Core.TimeData(0, 0.016f));
        var cell = Cell(em, TerritoryOwner.Blue);
        Cell(em, TerritoryOwner.Red);
        Cell(em, TerritoryOwner.Neutral);
        var blocked = Cell(em, TerritoryOwner.Blue);
        em.SetComponentData(blocked, new ArenaCell { OccupiedByBuilding = true });
        var blue = Figure(em, AffiliationColor.Blue, 10, 7, 3);
        var red = Figure(em, AffiliationColor.Red, 20, 0, 20);
        var neutral = Figure(em, AffiliationColor.Neutral, 30, 18, 12);
        var system = world.GetOrCreateSystemManaged<RoundScoreSystem>();
        system.Update();
        var score = em.GetComponentData<RoundResult>(match);
        Check(!score.Counted && score.BlueScore == 1 && score.RedScore == 1 && score.TotalPoints == 3,
            "Live score must count only unblocked cells.");
        Check(em.GetComponentData<CellOwner>(cell).Value == TerritoryOwner.Blue && em.GetBuffer<ScoredCell>(match).Length == 0,
            "Live counting changed territory or final snapshot.");
        em.SetComponentData(blue, new ColorAffiliation { Color = AffiliationColor.Red });
        system.Update();
        score = em.GetComponentData<RoundResult>(match);
        Check(score.BlueScore == 1 && score.RedScore == 1, "Figure ownership changed the territory score.");
        em.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Red });
        world.SetTime(new Unity.Core.TimeData(7.99, 0.016f));
        system.Update();
        Check(em.GetComponentData<RoundResult>(match).BlueScore == 1, "Bar changed too early");
        world.SetTime(new Unity.Core.TimeData(8, 0.016f));
        system.Update();
        Check(em.GetComponentData<RoundResult>(match).RedScore == 2, "8 second sample");
        em.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Blue });
        em.SetComponentData(match, new MatchState { Finished = true });
        system.Update();
        score = em.GetComponentData<RoundResult>(match);
        Check(score.Counted && score.BlueScore == 1 && score.RedScore == 1 && em.GetBuffer<ScoredCell>(match).Length == 2,
            "Final score differs from the live bar.");
        em.SetComponentData(red, new ColorAffiliation { Color = AffiliationColor.Blue });
        system.Update();
        Check(em.GetComponentData<RoundResult>(match).RedScore == 1, "Final score was recounted after field reset.");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritoryScoreAssets.PrefabPath);
        var root = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var view = root.GetComponent<TerritoryScoreView>();
            view.Display(score, 20.1f);
            Check(Mathf.Abs(view.BlueFill.anchorMax.x - 1f / 3) < 0.0001f &&
                Mathf.Abs(view.RedFill.anchorMin.x - 2f / 3) < 0.0001f && view.Timer.text == "0:21",
                "Bar fill, neutral gap or clock is wrong.");
            view.Display(new RoundResult { BlueCells = 1, TotalPoints = 3 }, 20);
            view.Display(new RoundResult { BlueCells = 2, TotalPoints = 3 }, 19);
            Check(!view.BlueFill.parent.Find("Midpoint") && view.BlueChange.anchorMax.x > view.BlueChange.anchorMin.x,
                "Expected a temporary white band without a midpoint");
            view.Display(new RoundResult(), -1);
            Check(view.BlueFill.anchorMax.x == 0 && view.RedFill.anchorMin.x == 1 && view.Timer.text == "0:00",
                "Empty score generated invalid fills.");
            Check(root.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), "HUD blocks arena input.");
            Check(root.GetComponentsInChildren<Image>().Where(i => i.name == "Robot").All(i => i.sprite != null), "Missing robot portrait.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }

        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var panel = shell.GetComponent<MatchViewLayout>().SimulationPanel;
        Check(panel.GetComponentsInChildren<TerritoryScoreView>(true).Length == 1, "HUD not installed in simulation panel.");
        Check(((RectTransform)panel.Find("ArenaViewport")).offsetMax == Vector2.zero, "HUD must overlay the arena.");

        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/Main.unity", OpenSceneMode.Additive);
        try
        {
            Check(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TerritoryScoreView>(true)).Count() == 1,
                "Saved Main scene does not inherit exactly one HUD.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }

        CheckWinner(score);
        int savedCells = AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritorySceneSetup.CellsPath)
            .GetComponentsInChildren<ArenaCellAuthoring>(true).Length;
        int visibleCells = AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritoryViewAssets.ViewPath)
            .GetComponent<Sprint2.Presentation.Arena.ArenaCellsView>().Cells.Length;
        return $"PASS: cell scoring, final snapshot, HUD, and winner including base destruction. Edit Mode only. Existing field assets: {savedCells} authored cells / {visibleCells} visual cells.";
    }

    private static void CheckWinner(RoundResult score)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Presentation/Results/Prefabs/RoundResults.prefab");
        var root = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var view = root.GetComponent<RoundResultsView>();
            score.BlueCells = 10;
            score.RedCells = 1;
            score.BlueBaseDestroyed = true;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var type = typeof(RoundResultsView);
            type.GetMethod("Show", flags).Invoke(view, new object[] { score });
            Check(view.Heading.text == "ПОБЕДА КРАСНЫХ" && view.BlueCount.text == "10" && view.RedCount.text == "1",
                "Base destruction must decide the winner without changing the cell count.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static Entity Cell(EntityManager em, TerritoryOwner owner)
    {
        var entity = em.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        em.SetComponentData(entity, new CellOwner { Value = owner });
        return entity;
    }

    private static Entity Figure(EntityManager em, AffiliationColor color, int capacity, int blue, int red)
    {
        var entity = em.CreateEntity(typeof(Wall), typeof(WallPaint), typeof(ColorAffiliation));
        em.SetComponentData(entity, new ColorAffiliation { Color = color });
        em.SetComponentData(entity, new WallPaint { Capacity = capacity, Blue = blue, Red = red });
        return entity;
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}
