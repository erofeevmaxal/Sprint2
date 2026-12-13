using System.IO;
using Sprint2.Presentation.Simulation;
using Sprint2.Training;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    public static partial class TrainingHudAssets
    {
        public const string PrefabPath = "Assets/Game/Presentation/Training/Prefabs/TrainingHud.prefab";

        private static readonly Color Surface = Hex("101b31"), Face = Hex("1e3455"),
            TextInk = Hex("f1f6fd"), LightBlue = Hex("8cdcfa"), Lime = Hex("b7e98b");

        [MenuItem("Sprint2/Prepare Training HUD")]
        public static void Apply()
        {
            CreateHudPrefab();
            var contents = PrefabUtility.LoadPrefabContents(ProgrammingShellAssets.PrefabPath);
            try
            {
                ConfigureShell(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, ProgrammingShellAssets.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            AssetDatabase.SaveAssets();
        }

        internal static void ConfigureShell(GameObject shell)
        {
            var hud = shell.GetComponentInChildren<TrainingHud>(true);
            if (hud == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (prefab == null) prefab = CreateHudPrefab();
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, shell.transform);
                hud = instance.GetComponent<TrainingHud>();
            }
            hud.Controls = shell.GetComponent<MatchControlsView>();
            hud.Viewport = shell.GetComponentInChildren<ArenaViewportNavigation>(true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(hud);
        }

        private static GameObject CreateHudPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = Rect("TrainingHud", null);
            try
            {
                Fill(root);
                var hud = root.gameObject.AddComponent<TrainingHud>();
                BuildTarget(hud, root);
                var face = SurfaceBox("InstructionCard", root, Surface, true);
                hud.Card = face.rectTransform;
                hud.Card.anchorMin = hud.Card.anchorMax = new Vector2(0.5f, 1);
                hud.Card.pivot = new Vector2(0.5f, 1);
                hud.Card.anchoredPosition = new Vector2(0, -8);
                hud.Card.sizeDelta = new Vector2(710, 94);
                hud.Progress = Label("Progress", hud.Card, "ОБУЧЕНИЕ   1 / 8", 12, LightBlue);
                Place(hud.Progress.rectTransform, 16, 126, 7, 17);
                hud.Heading = Label("Heading", hud.Card, "Цель — уничтожить красную базу", 19, TextInk);
                hud.Heading.fontStyle = FontStyle.Bold;
                Stretch(hud.Heading.rectTransform, 16, 16, 26, 24);
                hud.Instruction = Label("Instruction", hud.Card, "Готовим учебную арену…", 16, TextInk);
                hud.Instruction.horizontalOverflow = HorizontalWrapMode.Wrap;
                hud.Instruction.verticalOverflow = VerticalWrapMode.Overflow;
                hud.Instruction.alignment = TextAnchor.UpperLeft;
                hud.Instruction.rectTransform.anchorMin = Vector2.zero;
                hud.Instruction.rectTransform.anchorMax = Vector2.one;
                hud.Instruction.rectTransform.offsetMin = new Vector2(16, 7);
                hud.Instruction.rectTransform.offsetMax = new Vector2(-16, -52);

                hud.Options = Action("Lessons", hud.Card, "Уроки", 13);
                Right(hud.Options, 8, 60);
                hud.Play = Action("Play", hud.Card, "Дальше", 13, true);
                hud.PlayText = hud.Play.GetComponentInChildren<Text>();
                Right(hud.Play, 74, 108);
                hud.Play.gameObject.SetActive(false);

                BuildAnswers(hud);
                var track = Box("Track", hud.Card, Face);
                track.raycastTarget = false;
                track.rectTransform.anchorMin = Vector2.zero;
                track.rectTransform.anchorMax = Vector2.right;
                track.rectTransform.offsetMin = new Vector2(5, 0);
                track.rectTransform.offsetMax = new Vector2(-5, 3);
                var progress = Box("Fill", track.transform, Lime);
                progress.raycastTarget = false;
                hud.Fill = progress.rectTransform;
                Fill(hud.Fill);
                hud.Fill.anchorMax = Vector2.up;
                BuildPause(hud, root);
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
    }
}
