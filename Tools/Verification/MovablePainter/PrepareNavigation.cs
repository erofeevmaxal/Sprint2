public static class PreparePainterNavigation
{
    public static string Run()
    {
        Sprint2.Editor.ArenaNavigationAssets.Rebuild();
        return "Saved navigation for the current arena grid and building footprints.";
    }
}
