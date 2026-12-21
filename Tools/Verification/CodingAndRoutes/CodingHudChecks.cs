using System;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Presentation.Results;
using Sprint2.Programming.Rules;
using Unity.Entities;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CodingHudChecks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only");
        var editor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Game/Prefabs/RuleEditor.prefab")).GetComponent<RuleEditor>();
        var score = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Game/Presentation/Results/Prefabs/TerritoryScore.prefab"),editor.transform)
            .GetComponent<TerritoryScoreView>();
        bool sandbox = SoloSession.Sandbox;
        var previous = World.DefaultGameObjectInjectionWorld;
        using var world = new World("Coding HUD", WorldFlags.Editor);
        try
        {
            ((RectTransform)editor.transform).sizeDelta = new Vector2(1024,768);
            typeof(RuleEditor).GetMethod("ShowFirstUse",Hidden).Invoke(editor,new object[]{
                "Робот проверяет условия сверху вниз и выполняет первую подходящую строку. Если выше стоит «Всегда», до этой строки он не дойдёт."});
            var hint = editor.Hint;
            Color32 background = hint.transform.parent.GetComponent<UnityEngine.UI.Image>().color;
            if (background.r != 255 || background.g != 225 || background.b != 40 || hint.color.grayscale > .2f)
                throw new Exception("Yellow background and dark text");
            if (hint.fontSize != 22 || hint.resizeTextForBestFit || hint.rectTransform.rect.width < 450 ||
                hint.rectTransform.rect.height < hint.preferredHeight) throw new Exception("Hint bounds");
            typeof(RuleEditor).GetMethod("HideHint",Hidden).Invoke(editor,null);
            if (!hint.resizeTextForBestFit || hint.fontSize != 14) throw new Exception("Tooltip restore");

            SoloSession.Sandbox = false;
            World.DefaultGameObjectInjectionWorld = world;
            var em = world.EntityManager;
            var match = em.CreateEntity(typeof(RoundResult),typeof(RoundClock),typeof(MatchState));
            em.SetComponentData(match,new MatchState { Running = true });
            var windows = em.AddBuffer<CodingWindow>(match);
            windows.Add(new CodingWindow { At = 60, Seconds = 30 });
            windows.Add(new CodingWindow { At = 420, Seconds = 60 });
            var clock = new RoundClock { Duration = 600, Elapsed = 12.5, Remaining = 587.5f };
            void Expect(string countdown)
            {
                em.SetComponentData(match,clock);
                typeof(TerritoryScoreView).GetMethod("LateUpdate",Hidden).Invoke(score,null);
                string text = score.Timer.text;
                if (!text.StartsWith("9:48") || (countdown == null ? text.Contains("Coding") : !text.Contains(countdown)))
                    throw new Exception("Unexpected clock " + text);
            }
            Expect("0:48");
            clock.Coding = new CodingPhase { Next = 1, Window = windows[0] };
            Expect(null);
            clock.Coding.Window = default;
            Expect("6:48");
            SoloSession.Sandbox = true;
            Expect(null);
            SoloSession.Sandbox = false;
            clock.Coding.Next = 2;
            Expect(null);
            return "PASS: large hint fits, tooltip restored, countdown, active phase, sandbox, final phase";
        }
        finally
        {
            World.DefaultGameObjectInjectionWorld = previous;
            SoloSession.Sandbox = sandbox;
            Object.DestroyImmediate(editor.gameObject);
        }
    }
}
