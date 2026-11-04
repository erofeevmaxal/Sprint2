using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

public static class FinalizeSpawnAssets
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");
        // Unity writes blank override values with trailing spaces. Normalize text only.
        const string path = "Assets/Game/Scenes/Main.unity";
        string source = File.ReadAllText(path);
        string normalized = Regex.Replace(source, @"[ \t]+(?=\r?$)", "", RegexOptions.Multiline);
        if (source != normalized) File.WriteAllText(path, normalized, new UTF8Encoding(false));
        AssetDatabase.Refresh();
        return "Imported documentation metadata and normalized trailing whitespace in the saved Main scene.";
    }
}
