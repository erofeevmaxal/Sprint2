using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Sprint2.Editor;
using Sprint2.Programming.Help;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class BlockHelpChecks
{
    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        CheckCatalog();
        CheckPreferences();
        CheckViews();
        return "PASS: active palette and generated reference coverage; search and related articles; favorites persistence/recovery; saved view references and four viewport layouts. No Play Mode.";
    }

    private static void CheckCatalog()
    {
        var all = BlockHelpCatalog.All;
        var palette = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Programming/Blocks/toolbox.json");
        Require(palette != null, "Missing active toolbox asset.");
        var active = JObject.Parse(palette.text)["BlockCategoryList"]
            .SelectMany(category => category["BlockList"].Values<string>()).Distinct().ToArray();
        Require(active.Length == 44 && all.Count == 45, "Expected 44 palette types and one generated object reference.");
        Require(all.Select(entry => entry.Type).Distinct().Count() == all.Count, "Duplicate article type.");
        foreach (string type in active.Concat(new[] { "unit_map_object" }))
            Require(BlockHelpCatalog.TryGet(type, out _), "Missing article: " + type);
        foreach (var entry in all)
        {
            Require(new[] { entry.Title, entry.Category, entry.Summary, entry.Usage, entry.Example,
                entry.Notes, entry.ValueType }.All(value => !string.IsNullOrWhiteSpace(value)), "Incomplete article: " + entry.Type);
            Require(entry.Related.All(type => BlockHelpCatalog.TryGet(type, out _)), "Broken related article: " + entry.Type);
            Require(BlockHelpCatalog.Search(entry.Type, null)[0].Type == entry.Type, "Exact type lost first place: " + entry.Type);
            Require(BlockHelpCatalog.Search(entry.Title, null)[0].Type == entry.Type, "Exact title lost first place: " + entry.Type);
        }
        Require(!BlockHelpCatalog.TryGet(null, out _) && !BlockHelpCatalog.TryGet("missing", out _), "Unknown article lookup.");
        Require(BlockHelpCatalog.Search(null, null).Count == all.Count
            && BlockHelpCatalog.Search("   ", " ").Count == all.Count, "Empty search must show the catalog.");
        Require(BlockHelpCatalog.Search("ЕХАТЬ ВПЕРЕД", null)[0].Type == "unit_move_forward", "Russian case or ё/е search.");
        Require(BlockHelpCatalog.Search("UNIT_SHOOT", null)[0].Type == "unit_shoot", "English case search.");
        Require(BlockHelpCatalog.Search("кандидат фильтре", null)[0].Type == "unit_candidate", "Multiword title ranking.");
        Require(BlockHelpCatalog.Search("атака несуществующееслово", null).Count == 0, "Search must require every word.");
        Require(BlockHelpCatalog.Search("", "missing").Count == 0, "Unknown category should be empty.");
        foreach (string category in BlockHelpCatalog.Categories)
        {
            var matches = BlockHelpCatalog.Search("", category.ToUpperInvariant());
            Require(matches.Count == all.Count(entry => entry.Category == category)
                && matches.All(entry => entry.Category == category), "Category filtering: " + category);
        }
        string longQuery = "unit_shoot".PadRight(128) + "ignored_after_limit";
        Require(BlockHelpCatalog.Search(longQuery, null)[0].Type == "unit_shoot", "Query length limit.");
    }

    private static void CheckPreferences()
    {
        string key = BlockHelpPreferences.Key;
        bool existed = PlayerPrefs.HasKey(key);
        string original = PlayerPrefs.GetString(key, "");
        try
        {
            PlayerPrefs.DeleteKey(key);
            var preferences = new BlockHelpPreferences();
            preferences.Load();
            Require(BlockHelpCatalog.All.All(entry => !preferences.Contains(entry.Type)), "Fresh favorites should be empty.");
            preferences.Toggle("unit_shoot");
            preferences.Toggle("unit_wait");
            var loaded = new BlockHelpPreferences();
            loaded.Load();
            Require(loaded.Contains("unit_shoot") && loaded.Contains("unit_wait"), "Favorites did not persist.");
            loaded.Toggle("unit_shoot");
            preferences.Load();
            Require(!preferences.Contains("unit_shoot") && preferences.Contains("unit_wait"), "Favorite removal did not persist.");

            PlayerPrefs.SetString(key, "{\"types\":[\"unit_shoot\",\"removed_block\",null,\"unit_shoot\"]}");
            loaded.Load();
            Require(loaded.Contains("unit_shoot") && !loaded.Contains("removed_block") && !loaded.Contains(null),
                "Unknown IDs were accepted or a valid favorite was lost.");
            string before = PlayerPrefs.GetString(key);
            loaded.Toggle("removed_block");
            Require(PlayerPrefs.GetString(key) == before, "Unknown favorite changed persisted data.");
            foreach (string invalid in new[] { "{not-json", "{\"types\":null}" })
            {
                PlayerPrefs.SetString(key, invalid);
                loaded.Load();
                Require(BlockHelpCatalog.All.All(entry => !loaded.Contains(entry.Type)), "Invalid favorites were not cleared safely.");
            }
        }
        finally
        {
            if (existed) PlayerPrefs.SetString(key, original);
            else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    private static void CheckViews()
    {
        var panelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BlockHelpAssets.PanelPath);
        var tooltipAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BlockHelpAssets.TooltipPath);
        Require(panelAsset != null && tooltipAsset != null, "Run Sprint2/Prepare Block Help before checking saved views.");
        Require(!panelAsset.activeSelf && !tooltipAsset.activeSelf, "Saved help views must start hidden.");
        CheckReferences(panelAsset.GetComponent<BlockHelpPanel>());
        CheckReferences(tooltipAsset.GetComponent<BlockHelpTooltip>());
        CheckSerializedReferences(panelAsset);
        CheckSerializedReferences(tooltipAsset);
        Require(panelAsset.GetComponent<Graphic>() is { raycastTarget: true }, "Modal help background does not block pointer input.");
        var group = tooltipAsset.GetComponent<CanvasGroup>();
        Require(group != null && !group.interactable && !group.blocksRaycasts
            && tooltipAsset.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget),
            "Tooltip intercepts pointer input.");

        // Load only the view in Unity's temporary prefab scene; no runtime editor or UBlockly fixture.
        var root = PrefabUtility.LoadPrefabContents(BlockHelpAssets.PanelPath);
        try
        {
            var panel = root.GetComponent<BlockHelpPanel>();
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root.transform.localScale = Vector3.one;
            root.SetActive(true);
            var tooltip = ((GameObject)PrefabUtility.InstantiatePrefab(tooltipAsset, root.transform)).GetComponent<BlockHelpTooltip>();
            Require(panel.Results.Length >= BlockHelpCatalog.All.Count, "Saved results do not fit the catalog.");
            Require(panel.Related.Length >= BlockHelpCatalog.All.Max(entry => entry.Related.Length), "Related article buttons are missing.");
            var longest = BlockHelpCatalog.All.OrderByDescending(entry => entry.Summary.Length + entry.Usage.Length
                + entry.Notes.Length + entry.Example.Length).First();
            foreach (var size in new[] { new Vector2(1280, 720), new Vector2(1920, 1080),
                new Vector2(800, 900), new Vector2(600, 900) })
            {
                panel.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
                panel.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
                panel.ApplyLayout();
                panel.SetResults(BlockHelpCatalog.All, longest.Type);
                panel.ShowEntry(longest);
                Rebuild(panel);
                Require(Inside(panel.Rect.rect, Bounds(panel.Rect, panel.Window)), "Window escapes canvas at " + size);
                foreach (var control in new Component[] { panel.Close, panel.SearchInput, panel.ClearSearch,
                    panel.CategoryDropdown, panel.FavoritesOnly, panel.ListScroll, panel.DetailsScroll })
                    Require(Inside(panel.Window.rect, Bounds(panel.Window, (RectTransform)control.transform)),
                        control.name + " escapes window at " + size);
                foreach (var scroll in new[] { panel.ListScroll, panel.DetailsScroll })
                {
                    Require(scroll.viewport.rect.width > 0 && scroll.viewport.rect.height > 0
                        && scroll.content.rect.width > 0 && scroll.content.rect.height > 0, "Collapsed scroll at " + size);
                    foreach (var button in scroll.content.GetComponentsInChildren<Button>())
                        Require(Inside(scroll.content.rect, Bounds(scroll.content, (RectTransform)button.transform)),
                            button.name + " escapes scroll content at " + size);
                }
                Require(panel.DetailsTitle.text == longest.Title && panel.RelatedTypes.SequenceEqual(longest.Related),
                    "Displayed article or related targets differ from the selected article.");
                CheckContextScroll(panel);
                panel.SetResults(Array.Empty<BlockHelpEntry>(), null);
                Require(panel.CurrentResults.Count == 0 && panel.EmptyResults.gameObject.activeSelf
                    && !panel.FavoriteButton.gameObject.activeSelf, "Empty results retain stale controls.");
                panel.SetResults(new[] { longest }, longest.Type);
                panel.ShowEntry(longest);
                Require(!panel.EmptyResults.gameObject.activeSelf && panel.FavoriteButton.gameObject.activeSelf,
                    "Returning from empty results did not restore the article.");
                tooltip.Show(longest);
                foreach (var point in new[] { Vector2.zero, size, new Vector2(size.x, 0), new Vector2(0, size.y) })
                {
                    tooltip.Place(point);
                    Require(Inside(panel.Rect.rect, Bounds(panel.Rect, tooltip.Rect)), "Tooltip escapes canvas at " + size);
                }
                CheckTooltipBoundary(panel, tooltip);
                tooltip.Hide();
                Require(!tooltip.gameObject.activeSelf, "Tooltip did not hide.");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void Rebuild(BlockHelpPanel panel)
    {
        panel.Rect.ForceUpdateRectTransforms();
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel.Rect);
        Canvas.ForceUpdateCanvases();
    }

    private static void CheckContextScroll(BlockHelpPanel panel)
    {
        string last = BlockHelpCatalog.All.Last().Type;
        panel.ListScroll.verticalNormalizedPosition = 1;
        panel.SetResults(BlockHelpCatalog.All, last);
        Rebuild(panel);
        Require(Mathf.Abs(panel.ListScroll.verticalNormalizedPosition - 1) < 0.001f,
            "Ordinary selection unexpectedly scrolled the list.");
        panel.EnsureSelectedVisible(last);
        Require(Inside(panel.ListScroll.viewport.rect,
            Bounds(panel.ListScroll.viewport, (RectTransform)panel.Results[panel.CurrentResults.Count - 1].transform)),
            "Context navigation did not reveal the last result.");
        float position = panel.ListScroll.verticalNormalizedPosition;
        panel.SetResults(BlockHelpCatalog.All, BlockHelpCatalog.All[0].Type);
        Require(Mathf.Abs(panel.ListScroll.verticalNormalizedPosition - position) < 0.001f,
            "Changing selection reset the user's scroll position.");
        panel.EnsureSelectedVisible(BlockHelpCatalog.All[0].Type);
        Require(Inside(panel.ListScroll.viewport.rect,
            Bounds(panel.ListScroll.viewport, (RectTransform)panel.Results[0].transform)),
            "Context navigation did not reveal the first result.");
    }

    private static void CheckTooltipBoundary(BlockHelpPanel panel, BlockHelpTooltip tooltip)
    {
        var editor = new GameObject("TooltipBoundaryCheck", typeof(RectTransform)).GetComponent<RectTransform>();
        editor.SetParent(panel.transform, false);
        try
        {
            BlockHelpCatalog.TryGet("unit_int", out var number);
            var longest = BlockHelpCatalog.All.OrderByDescending(entry =>
                entry.Title.Length + entry.Summary.Length + entry.ValueType.Length).First();
            foreach (float split in new[] { 0.45f, 0.6f })
            {
                editor.anchorMin = Vector2.zero;
                editor.anchorMax = new Vector2(split, 1);
                editor.offsetMin = Vector2.zero;
                editor.offsetMax = new Vector2(0, -64);
                editor.ForceUpdateRectTransforms();
                foreach (var entry in new[] { number, longest })
                {
                    tooltip.Show(entry);
                    foreach (bool bottom in new[] { false, true })
                    {
                        var point = new Vector2(editor.rect.xMax - 12,
                            bottom ? editor.rect.yMin + 12 : editor.rect.yMax - 12);
                        var screen = RectTransformUtility.WorldToScreenPoint(null, editor.TransformPoint(point));
                        tooltip.Place(screen, editor);
                        var bounds = Bounds(editor, tooltip.Rect);
                        Require(Inside(editor.rect, bounds) && Inside(panel.Rect.rect, Bounds(panel.Rect, tooltip.Rect)),
                            "Tooltip escaped the editor into the arena: " + entry.Type + ", split " + split);
                        if (editor.rect.width >= bounds.width + 40)
                            Require(bounds.xMax < point.x, "Tooltip did not flip left at the editor's right edge.");
                        if (bottom && editor.rect.height >= bounds.height + 40)
                            Require(bounds.yMin > point.y, "Tooltip did not flip above the bottom edge.");
                    }
                }
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(editor.gameObject); }
    }

    private static void CheckReferences(Component component)
    {
        Require(component != null, "Saved view component is missing.");
        foreach (var field in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                Require((UnityEngine.Object)field.GetValue(component) != null, component.GetType().Name + "." + field.Name + " is missing.");
    }

    private static void CheckSerializedReferences(GameObject root)
    {
        foreach (var component in root.GetComponentsInChildren<Component>(true))
        {
            Require(component != null, "Missing component script.");
            using var serialized = new SerializedObject(component);
            var property = serialized.GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                    Require(property.objectReferenceValue != null || property.objectReferenceInstanceIDValue == 0,
                        component.name + "." + property.propertyPath + " has a broken reference.");
        }
    }

    private static Rect Bounds(RectTransform relativeTo, RectTransform target)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        var minimum = (Vector2)relativeTo.InverseTransformPoint(corners[0]);
        var maximum = minimum;
        foreach (var corner in corners)
        {
            var point = (Vector2)relativeTo.InverseTransformPoint(corner);
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }
        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }

    private static bool Inside(Rect outer, Rect inner) => inner.width > 0 && inner.height > 0
        && inner.xMin >= outer.xMin - 0.1f && inner.xMax <= outer.xMax + 0.1f
        && inner.yMin >= outer.yMin - 0.1f && inner.yMax <= outer.yMax + 0.1f;

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
