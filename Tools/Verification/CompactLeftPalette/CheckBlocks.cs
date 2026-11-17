using System;
using System.Collections.Generic;
using System.Reflection;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;

public static class CheckBlocks
{
    public static string Run()
    {
        int checkedBlocks = 0;
        float widest = 0;
        string widestName = "";
        var taller = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Programming/Blocks/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var block = root.GetComponent<BlockView>();
                if (block == null) continue;
                block.InToolbox = true;
                foreach (var view in root.GetComponentsInChildren<BaseView>(true)) view.InitComponents();
                Measure(block);
                Vector2 size = block.Size;
                Measure(block);
                if ((block.Size - size).sqrMagnitude > 0.01f)
                    throw new Exception("Unstable block layout: " + path);

                foreach (var input in root.GetComponentsInChildren<InputView>(true)) CheckRows(input);
                foreach (var group in root.GetComponentsInChildren<LineGroupView>(true)) CheckRows(group);
                if (block.Width > widest) { widest = block.Width; widestName = root.name; }
                if (block.Height > 80) taller.Add(root.name);
                checkedBlocks++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return "PASS: " + checkedBlocks + " block prefabs, stable layout, no overlapping fields. Widest: "
            + widestName + " = " + widest + ". Taller blocks: " + taller.Count;
    }

    private static void Measure(BaseView view)
    {
        foreach (var child in view.Childs) Measure(child);
        if (view is FieldLabelView || view is InputView || view is LineGroupView || view is BlockView)
        {
            var method = view.GetType().GetMethod("CalculateSize", BindingFlags.Instance | BindingFlags.NonPublic);
            view.Size = (Vector2)method.Invoke(view, null);
        }
    }

    private static void CheckRows(BaseView parent)
    {
        for (int i = 0; i < parent.Childs.Count; i++)
        {
            var child = parent.Childs[i];
            if (-child.XY.y + child.Height > parent.Height + 0.1f)
                throw new Exception("Child extends below " + parent.name);
            for (int j = i + 1; j < parent.Childs.Count; j++)
            {
                var other = parent.Childs[j];
                var a = new Rect(child.XY.x, -child.XY.y, child.Width, child.Height);
                var b = new Rect(other.XY.x, -other.XY.y, other.Width, other.Height);
                if (a.Overlaps(b)) throw new Exception("Overlapping fields in " + parent.name);
            }
        }
    }
}
