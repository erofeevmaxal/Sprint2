using System;
using UnityEditor;
using UnityEngine;

public static class RemoveRoundSkip
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
        using (var scope = new PrefabUtility.EditPrefabContentsScope("Assets/Game/Presentation/Results/Prefabs/RoundResults.prefab"))
        {
            var skip = scope.prefabContentsRoot.transform.Find("Content/Skip");
            if (skip != null) UnityEngine.Object.DestroyImmediate(skip.gameObject);
        }

        using (var scope = new PrefabUtility.EditPrefabContentsScope("Assets/Game/Prefabs/ProgrammingShell.prefab"))
        {
            var view = scope.prefabContentsRoot.GetComponentInChildren<Sprint2.Presentation.Results.RoundResultsView>(true);
            var mods = PrefabUtility.GetPropertyModifications(view.gameObject);
            PrefabUtility.SetPropertyModifications(view.gameObject, Array.FindAll(mods, m => m.propertyPath != "ArenaImage"));
        }

        return "Removed obsolete skip button and arena-image override.";
    }
}
