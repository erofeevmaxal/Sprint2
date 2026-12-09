using Sprint2.Programming.Help;
using UnityEngine;

public static class PreviewBlockHelp
{
    public static string Open()
    {
        var controller = Object.FindFirstObjectByType<BlockHelpController>();
        if (controller == null) return "No live help controller.";
        controller.Open("unit_shoot");
        return "Requested help for next idle frame.";
    }

    public static string Close()
    {
        var controller = Object.FindFirstObjectByType<BlockHelpController>();
        if (controller != null) controller.Close();
        return "Closed help.";
    }
}
