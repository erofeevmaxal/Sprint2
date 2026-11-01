public static class PrepareArenaPreview
{
    public static string Run()
    {
        Sprint2.Editor.ArenaPreviewSetup.Apply();
        return "Saved Main, the arena viewport, both robot prefabs and two robots per player base. Play Mode was not entered.";
    }
}
