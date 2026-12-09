using System;
using Sprint2.Presentation.Tutorial;
using UnityEngine;

public static class PreviewPractice
{
    public static string Open()
    {
        var controller = UnityEngine.Object.FindFirstObjectByType<TutorialController>();
        if (controller == null) throw new InvalidOperationException("Open Main in Play Mode first.");
        controller.Open();
        if (!controller.IsOpen) return "Wait for the match and editor to initialize.";
        if (!controller.Panel.Title.text.StartsWith("Практика", StringComparison.Ordinal))
            controller.Panel.Practice.onClick.Invoke();
        return "Opened practice introduction through its bound button; no program added.";
    }
}
