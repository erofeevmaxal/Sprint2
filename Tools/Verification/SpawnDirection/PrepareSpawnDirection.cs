using Sprint2.WorldObjects;
using UnityEditor;

public static class PrepareSpawnDirection
{
    public static string Run()
    {
        foreach (var name in new[] { "Generator", "Reservoir", "Beacon", "Cannon", "PlayerBase" })
        {
            string folder = name == "PlayerBase" ? "PlayerBase/" : "StationaryPOI/" + name + "/";
            string path = "Assets/Game/WorldObjects/" + folder + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<WorldObjectAuthoring>().HasDirection = name == "Cannon";
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return "Saved HasDirection: Cannon only.";
    }
}
