using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using Sprint2.Programming.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class PrepareRuleEditor
{
    const string EditorPath = "Assets/Game/Prefabs/RuleEditor.prefab";
    const string ShellPath = "Assets/Game/Prefabs/ProgrammingShell.prefab";
    static readonly Color Ink = new Color32(14, 26, 48, 255);
    static readonly Color Plate = new Color32(30, 55, 83, 255);

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only");
        var root = Rect("RuleEditor", null);
        Fill(root);
        var ui = root.gameObject.AddComponent<RuleEditor>();
        ui.Pins = Rect("Waypoints", root);
        Fill(ui.Pins);

        ui.Template = Button("Tile", root, "", 0, 0, 46, 46);
        ui.Template.gameObject.SetActive(false);

        ui.Panel = Box("Program", root, new Color32(8, 19, 41, 128), 58, 106, 294, 202);
        ui.Title = Title(ui.Panel);
        ui.Close = Button("Close", ui.Panel, "", 0, 0, 32, 32);
        Corner(ui.Close.RectTransform(), Vector2.one, -10, -10);

        ui.Rows = Scroll("Rows", ui.Panel, 0, 0, 270, 100);
        var window = (RectTransform)ui.Rows.parent;
        Fill(window);
        window.offsetMin = new Vector2(12, 52);
        window.offsetMax = new Vector2(-12, -54);

        ui.Copy = Button("Copy", ui.Panel, "", 0, 0, 36, 34);
        ui.Paste = Button("Paste", ui.Panel, "", 0, 0, 36, 34);
        ui.Clear = Button("Clear", ui.Panel, "", 0, 0, 36, 34);
        Corner(ui.Copy.RectTransform(), Vector2.zero, 12, 9);
        Corner(ui.Paste.RectTransform(), Vector2.zero, 52, 9);
        Corner(ui.Clear.RectTransform(), Vector2.zero, 92, 9);

        ui.Toggle = Button("Toggle", root, "", 0, 106, 52, 60);
        ui.Toggle.image.color = new Color32(194, 248, 117, 255);
        ui.Toggle.Icon.color = Ink;
        ui.Toggle.Icon.rectTransform.sizeDelta = new Vector2(26, 26);
        ui.Rail = Scroll("Programs", root, 0, 172, 52, 400);

        ui.Form = MenuBox("Parameters", root);
        ui.Popup = MenuBox("Menu", root);
        ui.Options = Scroll("Choices", ui.Popup, 0, 0, 230, 350);
        Fill((RectTransform)ui.Options.parent);

        var tip = Box("Hint", root, Ink, 0, 0, 248, 46);
        tip.GetComponent<Image>().raycastTarget = false;
        ui.Hint = Label(tip, "", 14, 236, 46);
        ui.Hint.horizontalOverflow = HorizontalWrapMode.Wrap;
        tip.gameObject.SetActive(false);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, EditorPath);
        Object.DestroyImmediate(root.gameObject);
        var shell = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            var menu = shell.GetComponent<ProgrammingMenu>();
            if (menu != null)
            {
                Object.DestroyImmediate(menu.Editor.gameObject);
                Object.DestroyImmediate(menu.Splitter.gameObject);
                Object.DestroyImmediate(menu);
            }
            foreach (string name in new[] { "Header", "ProgramWarning", "MapSelections", "ShowMapSelections", "RuleEditor" })
            {
                var old = Find(shell.transform, name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            Fill((RectTransform)shell.transform.Find("Content"));
            Fill(shell.GetComponent<MatchViewLayout>().SimulationPanel);
            var editor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, shell.transform);
            shell.GetComponent<MatchControlsView>().Editor = editor.GetComponent<RuleEditor>();
            PrefabUtility.SaveAsPrefabAsset(shell, ShellPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(shell); }
        AssetDatabase.SaveAssets();
        return "Rule editor and shell saved.";
    }

    static Transform Find(Transform parent, string name)
    {
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static RectTransform RectTransform(this RuleButton b) => (RectTransform)b.transform;

    static RectTransform Rect(string name, Transform parent)
    {
        var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void Fill(RectTransform t)
    {
        t.anchorMin = Vector2.zero;
        t.anchorMax = Vector2.one;
        t.offsetMin = t.offsetMax = Vector2.zero;
    }

    static void Corner(RectTransform t, Vector2 pivot, float x, float y)
    {
        t.pivot = t.anchorMin = t.anchorMax = pivot;
        t.anchoredPosition = new Vector2(x, y);
    }

    static RectTransform Box(string name, Transform parent, Color color, float x, float y, float w, float h)
    {
        var rect = Rect(name, parent);
        Corner(rect, Vector2.up, x, -y);
        rect.sizeDelta = new Vector2(w, h);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Presentation/Menu/Textures/Rounded.png");
        image.type = Image.Type.Sliced;
        return rect;
    }

    static RectTransform MenuBox(string name, RectTransform parent)
    {
        var rect = Box(name, parent, new Color32(11, 21, 45, 255), 0, 0, 258, 138);
        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectDistance = Vector2.one;
        outline.effectColor = new Color32(108, 207, 238, 255);
        rect.gameObject.SetActive(false);
        return rect;
    }

    static Text Label(Transform parent, string caption, int size, float width, float height)
    {
        var t = Rect("Text", parent);
        t.sizeDelta = new Vector2(width, height);
        var label = t.gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = caption;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.supportRichText = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 9;
        label.resizeTextMaxSize = size;
        label.raycastTarget = false;
        return label;
    }

    static RuleButton Button(string name, Transform parent, string caption, float x, float y, float width, float height)
    {
        var t = Box(name, parent, Plate, x, y, width, height);
        var b = t.gameObject.AddComponent<RuleButton>();
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.targetGraphic = t.GetComponent<Image>();
        b.Caption = Label(t, caption, 14, width, height);
        var icon = Rect("Symbol", t);
        icon.sizeDelta = new Vector2(20, 20);
        b.Icon = icon.gameObject.AddComponent<RuleIcon>();
        b.Icon.raycastTarget = false;
        return b;
    }

    static InputField Title(RectTransform panel)
    {
        var t = Box("Name", panel, new Color32(14, 29, 52, 168), 12, 10, 200, 32);
        t.anchorMax = Vector2.one;
        t.sizeDelta = new Vector2(-62, 32);
        var text = Label(t, "Программа 1", 16, 200, 32);
        Fill(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(8, 0);
        text.rectTransform.offsetMax = new Vector2(-8, 0);
        text.alignment = TextAnchor.MiddleLeft;
        text.resizeTextForBestFit = false;
        var field = t.gameObject.AddComponent<InputField>();
        field.targetGraphic = t.GetComponent<Image>();
        field.textComponent = text;
        field.characterLimit = 22;
        field.text = "Программа 1";
        return field;
    }

    static RectTransform Scroll(string name, RectTransform parent, float x, float y, float w, float h)
    {
        var view = Box(name, parent, Color.clear, x, y, w, h);
        view.gameObject.AddComponent<RectMask2D>();
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        var content = Rect("Content", view);
        Corner(content, Vector2.up, 0, 0);
        content.sizeDelta = new Vector2(w, h);
        scroll.content = content;
        scroll.viewport = view;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 28;
        return content;
    }
}
