public static class PrepareSimulation
{
    public static string Run()
    {
        Sprint2.Editor.SimulationSceneSetup.Apply();
        return "Saved match, four separate executors and bodies, arena collision prefabs, Main subscene, ready controls and persistent warning. Play Mode was not entered.";
    }
}
