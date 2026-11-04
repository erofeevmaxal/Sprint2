public static class PrepareTerritory
{
    public static string Run()
    {
        Sprint2.Editor.TerritorySceneSetup.Apply();
        return "Saved cell entities, clipped territory mesh, 120-second round settings and results UI. Play Mode was not entered.";
    }
}
