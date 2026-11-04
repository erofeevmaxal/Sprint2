using UnityEditor;
using UnityEngine;
using System.Linq;

public static class ImportArt
{
    public static string Run()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        int buildings = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Buildings.png").OfType<Sprite>().Count();
        int robots = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Robots.png").OfType<Sprite>().Count();
        if (buildings != 15 || robots != 48) throw new System.Exception("Unexpected imported sprite count.");
        return "Imported 15 building sprites and 48 robot cells. Play Mode was not entered.";
    }
}
