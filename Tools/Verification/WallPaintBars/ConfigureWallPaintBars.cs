using System;
using System.Linq;
using Sprint2.Editor;
using Sprint2.Presentation.Paint;
using UnityEditor;
using UnityEngine;

public static class ConfigureWallPaintBars
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only.");
        ArenaPreviewSetup.UpdateViewport();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var view = prefab.GetComponentInChildren<WallPaintBarsView>(true);
        if (view == null || view.Graphic == null || view.Graphic.raycastTarget
            || view.Graphic.GetComponent<CanvasRenderer>() == null)
            throw new InvalidOperationException("Wall paint bars are not configured.");

        return $"Configured {view.name}: hold {view.ChangeDuration}s, fade {view.FadeDuration}s; " +
            $"graphics: {prefab.GetComponentsInChildren<WallPaintBarsGraphic>(true).Count()}.";
    }
}
