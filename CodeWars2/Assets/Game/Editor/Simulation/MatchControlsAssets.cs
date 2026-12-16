using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    internal static class MatchControlsAssets
    {
        internal static void Apply(GameObject root)
        {
            var view = root.GetComponent<MatchControlsView>();
            if (view == null) view = root.AddComponent<MatchControlsView>();
            view.RobotPortraits = System.Array.ConvertAll(new[] { "Common", "Tank", "Healer", "Ram", "Push" },
                name => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/RobotBodies/{name}.png"));
            view.TutorialPortraits = System.Array.ConvertAll(System.Enum.GetNames(typeof(Sprint2.Robots.Shooting.RobotKind)),
                name => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/RobotBodies/{name}.png"));
            var editor = root.GetComponentInChildren<Programming.Rules.RuleEditor>(true);
            if (editor == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/RuleEditor.prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                editor = instance.GetComponent<Programming.Rules.RuleEditor>();
            }
            view.Editor = editor;
            Fill((RectTransform)root.transform.Find("Content"));
            Fill(root.GetComponent<MatchViewLayout>().SimulationPanel);
        }

        internal static void LimitRobotTabs(GameObject root)
        {
            var editor = root.GetComponent<NativeProgrammingEditor>();
            for (int i = 2; i < editor.UnitButtons.Length; i++)
                Object.DestroyImmediate(editor.UnitButtons[i].gameObject);
            System.Array.Resize(ref editor.UnitButtons, 2);
            for (int i = 0; i < 2; i++)
            {
                var rect = (RectTransform)editor.UnitButtons[i].transform;
                Top(rect, i * 0.5f, (i + 1) * 0.5f, 0, 36);
                editor.UnitButtons[i].GetComponentInChildren<Text>().text = $"Робот {i + 1}";
            }
        }
    }
}
