using System.IO;
using Sprint2.Programming;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class NativeProgrammingSetup
    {
        private const string Vendor = "Assets/ThirdParty/UBlockly/";
        private const string Data = "Assets/Game/Programming/Blocks/";
        private const string EditorPrefab = "Assets/Game/Prefabs/ProgrammingEditor.prefab";

        [MenuItem("Sprint2/Setup Native Programming")]
        public static void Create()
        {
            ConfigureBlocks();
            ProgrammingDialogSetup.Create();
            ProgrammingBlockAppearance.Configure();
            BuildEditor();
            const string lobbyPath = "Assets/Game/Prefabs/LobbyMenu.prefab";
            var lobby = PrefabUtility.LoadPrefabContents(lobbyPath);
            Attach(lobby);
            ProgrammingInterfaceSetup.Configure(lobby);
            PrefabUtility.SaveAsPrefabAsset(lobby, lobbyPath);
            PrefabUtility.UnloadPrefabContents(lobby);
            AssetDatabase.SaveAssets();
            Debug.Log("Native UBlockly editor and block prefabs saved.");
        }

        public static void Attach(GameObject lobby)
        {
            var oldEditor = lobby.transform.Find("ProgrammingEditor");
            if (oldEditor != null) Object.DestroyImmediate(oldEditor.gameObject);
            foreach (var component in lobby.GetComponents<MonoBehaviour>())
                if (component != null && component.GetType().Name == "WebViewObject")
                    Object.DestroyImmediate(component);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EditorPrefab);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, lobby.transform);
            instance.name = "ProgrammingEditor";
            lobby.GetComponent<ProgrammingMenu>().Editor = instance.GetComponent<NativeProgrammingEditor>();
            instance.SetActive(false);
        }

        private static void ConfigureBlocks()
        {
            var settings = AssetDatabase.LoadAssetAtPath<BlockResMgr>(Vendor + "UserData/Resources/BlockResSettings.asset");
            var serialized = new SerializedObject(settings);
            SetTextList(serialized, "m_BlockJsonFiles", Data + "unit.json", false);
            SetTextList(serialized, "m_ToolboxFiles", Data + "toolbox.json", true);
            SetTextList(serialized, "m_I18nFiles", Data + "ru.json", true);
            serialized.FindProperty("m_BlockViewPrefabPath").stringValue = Data + "Prefabs/";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);

            var views = AssetDatabase.LoadAssetAtPath<BlockViewSettings>(Vendor + "UserData/Resources/BlockViewSettings.asset");
            Directory.CreateDirectory(Data + "Prefabs");
            var mask = new GameObject("ToolboxMask", typeof(RectTransform), typeof(Image), typeof(UIEventListener));
            mask.GetComponent<Image>().color = Color.clear;
            views.PrefabToolboxMask = PrefabUtility.SaveAsPrefabAsset(mask, Data + "Prefabs/ToolboxMask.prefab");
            Object.DestroyImmediate(mask);
            EditorUtility.SetDirty(views);

            // Upgrade the imported Unity 2017 UI prefabs to the project's font.
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Vendor.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var contents = PrefabUtility.LoadPrefabContents(path);
                foreach (var label in contents.GetComponentsInChildren<Text>(true))
                    label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
            }

            AssetDatabase.SaveAssets();
            Blockly.Dispose();
            Blockly.Init();
            var workspace = new Workspace();
            settings.ClearBlockViewPrefabs();
            foreach (string type in BlockFactory.Instance.GetAllBlockDefinitions().Keys)
            {
                var block = workspace.NewBlock(type);
                var view = BlockViewBuilder.BuildBlockView(block);
                var prefab = PrefabUtility.SaveAsPrefabAsset(view, Data + "Prefabs/" + view.name + ".prefab");
                settings.AddBlockViewPrefab(prefab);
                Object.DestroyImmediate(view);
            }
            workspace.Dispose();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        private static void SetTextList(SerializedObject settings, string property, string path, bool selected)
        {
            var list = settings.FindProperty(property);
            list.arraySize = 1;
            var item = list.GetArrayElementAtIndex(0);
            item.FindPropertyRelative("IndexName").stringValue = Path.GetFileNameWithoutExtension(path);
            item.FindPropertyRelative("ResName").stringValue = Path.GetFileNameWithoutExtension(path);
            item.FindPropertyRelative("TextFile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (selected) item.FindPropertyRelative("Selected").boolValue = true;
        }

        private static void BuildEditor()
        {
            var root = new GameObject("ProgrammingEditor", typeof(RectTransform), typeof(Image), typeof(NativeProgrammingEditor));
            root.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(MatchViewLayout.EditorWidth, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var editor = root.GetComponent<NativeProgrammingEditor>();

            var area = new GameObject("WorkspaceArea", typeof(RectTransform), typeof(RectMask2D), typeof(NativeWorkspaceLayout));
            area.transform.SetParent(root.transform, false);
            SetRect(area.GetComponent<RectTransform>(), 0, 0.10f, 1, 0.78f);
            var workspacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Vendor + "Source/UGUI/Prefabs/Workspace.prefab");
            var workspace = (GameObject)PrefabUtility.InstantiatePrefab(workspacePrefab, area.transform);
            PrefabUtility.UnpackPrefabInstance(workspace, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            editor.Workspace = workspace.GetComponent<WorkspaceView>();
            var workspaceRect = workspace.GetComponent<RectTransform>();
            workspaceRect.anchorMin = workspaceRect.anchorMax = workspaceRect.pivot = new Vector2(0, 1);
            workspaceRect.anchoredPosition = Vector2.zero;
            area.GetComponent<NativeWorkspaceLayout>().Workspace = workspaceRect;

            // The game runs programs on the ECS server; the library's local runner UI is unnecessary.
            var workspaceSettings = new SerializedObject(editor.Workspace);
            workspaceSettings.FindProperty("m_PlayControlView").objectReferenceValue = null;
            workspaceSettings.ApplyModifiedPropertiesWithoutUndo();
            foreach (var runner in workspace.GetComponentsInChildren<PlayControlView>(true))
                runner.gameObject.SetActive(false);
            foreach (var xml in workspace.GetComponentsInChildren<XmlView>(true))
                xml.gameObject.SetActive(false);

            foreach (var oldToolbox in workspace.GetComponentsInChildren<BaseToolbox>(true))
                Object.DestroyImmediate(oldToolbox.gameObject);
            var toolboxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Vendor + "UserData/Toolboxs/Prefabs/ClassicToolbox.prefab");
            var toolbox = ((GameObject)PrefabUtility.InstantiatePrefab(toolboxPrefab, workspace.transform)).GetComponent<BaseToolbox>();
            workspaceSettings.Update();
            workspaceSettings.FindProperty("m_Toolbox").objectReferenceValue = toolbox;
            workspaceSettings.ApplyModifiedPropertiesWithoutUndo();

            editor.UnitButtons = new Button[3];
            for (int i = 0; i < 3; i++)
                editor.UnitButtons[i] = Button(root.transform, "Cube" + i, "Кубик " + (i + 1), i / 3f, 0.935f, (i + 1) / 3f, 0.99f);
            editor.NewButton = Button(root.transform, "New", "Очистить", 0, 0.865f, 0.5f, 0.925f);
            editor.ExampleButton = Button(root.transform, "Example", "Пример", 0.5f, 0.865f, 1, 0.925f);

            var input = DefaultControls.CreateInputField(new DefaultControls.Resources());
            input.name = "SaveName";
            input.transform.SetParent(root.transform, false);
            SetRect(input.GetComponent<RectTransform>(), 0, 0.795f, 0.65f, 0.855f);
            editor.SaveName = input.GetComponent<InputField>();
            editor.SaveName.text = "Программа";
            editor.SaveButton = Button(root.transform, "Save", "Сохранить", 0.65f, 0.795f, 1, 0.855f);

            var dropdown = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            dropdown.name = "SavedPrograms";
            dropdown.transform.SetParent(root.transform, false);
            SetRect(dropdown.GetComponent<RectTransform>(), 0, 0.04f, 0.65f, 0.095f);
            editor.Files = dropdown.GetComponent<Dropdown>();
            editor.LoadButton = Button(root.transform, "Load", "Загрузить", 0.65f, 0.04f, 1, 0.095f);
            editor.Feedback = MenuAssets.Label("Feedback", root.transform, "Перетащи блоки из категории «Команды».", 14,
                Vector2.zero, Vector2.zero, Color.white);
            SetRect(editor.Feedback.rectTransform, 0, 0, 1, 0.04f);

            foreach (var label in root.GetComponentsInChildren<Text>(true))
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ProgrammingToolsSetup.Configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, EditorPrefab);
            Object.DestroyImmediate(root);
        }

        private static Button Button(Transform parent, string name, string caption, float left, float bottom, float right, float top)
        {
            var button = MenuAssets.Button(name, parent, caption, Vector2.zero, new Color(0.17f, 0.23f, 0.34f), Vector2.zero);
            SetRect((RectTransform)button.transform, left, bottom, right, top);
            var text = button.GetComponentInChildren<Text>();
            text.fontSize = 16;
            SetRect(text.rectTransform, 0, 0, 1, 1);
            return button;
        }

        private static void SetRect(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = new Vector2(4, 2);
            rect.offsetMax = new Vector2(-4, -2);
            rect.localScale = Vector3.one;
        }
    }
}

