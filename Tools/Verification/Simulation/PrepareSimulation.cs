public static class PrepareSimulation
{
    public static string Run()
    {
        Sprint2.Editor.SimulationSceneSetup.Apply();
        return "Saved match, four separate executors and bodies, arena collision prefabs, Main subscene, match controls and persistent warning. Play Mode was not entered.";
    }
}
