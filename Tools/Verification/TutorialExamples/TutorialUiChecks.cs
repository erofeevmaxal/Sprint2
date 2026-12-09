using System;
using System.Linq;
using System.Reflection;
using Sprint2.Presentation.Menu;
using Sprint2.Presentation.Tutorial;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class TutorialUiChecks
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        var menu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab")
            .GetComponent<StartMenuView>();
        Require(menu.TutorialButton != null && menu.TutorialButton.transform.IsChildOf(menu.MainPanel.transform),
            "Saved start menu has no tutorial entry in its main panel.");
        CheckSerializedReferences(menu.gameObject);
        var preferences = new[] { "Version", "Page", "Completed" }.Select(name => "Sprint2.Tutorial." + name)
            .Select(key => new { Key = key, Exists = PlayerPrefs.HasKey(key), Value = PlayerPrefs.GetInt(key) }).ToArray();
        var root = PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/ProgrammingShell.prefab");
        TutorialController controller = null;
        try
        {
            controller = root.GetComponent<TutorialController>();
            Require(controller != null, "Saved shell has no tutorial controller.");
            CheckReferences(controller);
            CheckReferences(controller.Panel);
            CheckSerializedReferences(root);
            var panel = (RectTransform)controller.Panel.transform;
            Require(panel.parent == root.transform && controller.Content.parent == root.transform
                && controller.Editor.transform.IsChildOf(controller.Content), "Helper must be beside the playable content.");
            Require(controller.Menu.gameObject == root && controller.MatchControls.gameObject == root
                && controller.Highlight != controller.BaseHighlight
                && controller.Highlight.parent == root.transform && controller.BaseHighlight.parent == root.transform,
                "Controller references objects outside its shell or reuses one highlight.");
            Require(!panel.gameObject.activeSelf && !controller.Highlight.gameObject.activeSelf
                && !controller.BaseHighlight.gameObject.activeSelf, "Saved helper and highlights must start hidden.");
            Require(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(controller.Panel))
                == "Assets/Game/Presentation/Tutorial/Prefabs/TutorialPanel.prefab",
                "Shell lost its nested tutorial prefab.");
            Require(controller.Panel.GetComponent<Graphic>() is { raycastTarget: true }, "Helper background leaks pointer input.");
            foreach (var highlight in new[] { controller.Highlight, controller.BaseHighlight })
            {
                var graphics = highlight.GetComponentsInChildren<Graphic>(true);
                Require(graphics.Length > 0 && graphics.All(graphic => !graphic.raycastTarget), "Highlight blocks pointer input.");
            }
            Require(controller.ShooterExample != controller.RouteExample
                && !string.IsNullOrWhiteSpace(controller.ShooterExample.text)
                && !string.IsNullOrWhiteSpace(controller.RouteExample.text), "Missing or duplicated example assets.");
            Require(controller.Panel.BodyScroll.viewport != null && controller.Panel.BodyScroll.content != null,
                "Body scroll references are missing.");
            Require(controller.Panel.BodyScroll.verticalScrollbar != null
                && controller.Panel.BodyScroll.verticalScrollbar.navigation.mode == Navigation.Mode.None,
                "Tutorial body needs a saved scrollbar isolated from keyboard navigation.");

            root.GetComponent<CanvasScaler>().enabled = false;
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.transform.localScale = Vector3.one;
            foreach (var size in new[] { new Vector2(1280, 720), new Vector2(1920, 1080),
                new Vector2(800, 900), new Vector2(600, 900), new Vector2(640, 600) })
                CheckLayout(controller, size);
            return "PASS: saved tutorial references/nesting, pointer surfaces and scrollbar, page action metadata, five viewport sizes with readable instructions, and Close restoration. No Play Mode.";
        }
        finally
        {
            try
            {
                if (controller != null) Set(controller, "opened", false);
                PrefabUtility.UnloadPrefabContents(root);
            }
            finally
            {
                foreach (var preference in preferences)
                    if (preference.Exists) PlayerPrefs.SetInt(preference.Key, preference.Value);
                    else PlayerPrefs.DeleteKey(preference.Key);
                PlayerPrefs.Save();
            }
        }
    }

    private static void CheckLayout(TutorialController controller, Vector2 size)
    {
        var root = (RectTransform)controller.transform;
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
        var content = controller.Content;
        var panel = (RectTransform)controller.Panel.transform;
        var warning = (RectTransform)controller.MatchControls.WarningPanel.transform;
        Vector2 minimum = content.offsetMin, maximum = content.offsetMax;
        Vector2 warningMinimum = warning.offsetMin, warningMaximum = warning.offsetMax;
        Set(controller, "originalMinimum", minimum); Set(controller, "originalMaximum", maximum);
        Set(controller, "warning", warning);
        Set(controller, "originalWarningMinimum", warningMinimum); Set(controller, "originalWarningMaximum", warningMaximum);
        Set(controller, "opened", true);
        panel.gameObject.SetActive(true);
        controller.Highlight.gameObject.SetActive(true);
        controller.BaseHighlight.gameObject.SetActive(true);

        var pages = (Array)typeof(TutorialController).Assembly.GetType("Sprint2.Presentation.Tutorial.TutorialPages")
            .GetField("Steps", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        for (int page = 0; page <= pages.Length; page++)
        {
            Call(controller.Panel, "ShowPage", page % pages.Length, page == pages.Length, false);
            Call(controller, "ApplyLayout");
            root.ForceUpdateRectTransforms();
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            Canvas.ForceUpdateCanvases();
            Require(content.rect.width > 0 && content.rect.height > 0, "Helper consumed the playable area at " + size);
            Require(!Bounds(root, content).Overlaps(Bounds(root, panel)), "Helper overlaps playable content at " + size);
            Require(Inside(root.rect, Bounds(root, panel)), "Helper extends beyond the canvas at " + size);
            var viewport = controller.Panel.BodyScroll.viewport;
            Require(viewport.rect.width > 0 && viewport.rect.height >= 100
                && Inside(panel.rect, Bounds(panel, viewport)), "Body viewport collapsed or escaped the helper at " + size);
            Require(!string.IsNullOrWhiteSpace(controller.Panel.Body.text), "Page has no instructions.");
            var metadata = pages.GetValue(page % pages.Length);
            bool shooter = (bool)metadata.GetType().GetField("ShowShooter", Hidden).GetValue(metadata);
            bool route = (bool)metadata.GetType().GetField("ShowRoute", Hidden).GetValue(metadata);
            Require(controller.Panel.Shooter.gameObject.activeSelf == (page == pages.Length || shooter)
                && controller.Panel.Route.gameObject.activeSelf == (page == pages.Length || route),
                "Page actions no longer match their metadata.");
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
                Require(Inside(panel.rect, Bounds(panel, (RectTransform)button.transform)), button.name + " escapes helper at " + size);
        }
        // Return from Examples while Next is inactive: labels must remain addressable.
        Call(controller.Panel, "ShowPage", 0, false, false);
        controller.Close();
        Require(content.offsetMin == minimum && content.offsetMax == maximum
            && warning.offsetMin == warningMinimum && warning.offsetMax == warningMaximum,
            "Close failed to restore the playable area or warning position.");
        Require(!controller.IsOpen && !panel.gameObject.activeSelf && !controller.Highlight.gameObject.activeSelf
            && !controller.BaseHighlight.gameObject.activeSelf, "Close left helper visuals visible.");
    }

    private static void CheckReferences(Component component)
    {
        foreach (var field in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                Require((UnityEngine.Object)field.GetValue(component) != null, component.GetType().Name + "." + field.Name + " is missing.");
    }

    private static void CheckSerializedReferences(GameObject root)
    {
        foreach (var component in root.GetComponentsInChildren<Component>(true))
        {
            Require(component != null, "Shell has a missing component script.");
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
            minimum = Vector2.Min(minimum, point); maximum = Vector2.Max(maximum, point);
        }
        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }

    private static bool Inside(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 0.1f
        && inner.yMin >= outer.yMin - 0.1f && inner.xMax <= outer.xMax + 0.1f && inner.yMax <= outer.yMax + 0.1f;
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Hidden).SetValue(target, value);
    private static void Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Hidden).Invoke(target, args);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
