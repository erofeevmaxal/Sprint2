using System.IO;
using System.Linq;
using UnityEngine;

namespace Sprint2.Programming
{
    public static class ProgramStorage
    {
        private static string DirectoryPath => Path.Combine(Application.persistentDataPath, "Programs");

        public static string[] Names() => Directory.Exists(DirectoryPath)
            ? Directory.GetFiles(DirectoryPath, "*.json").Select(Path.GetFileNameWithoutExtension).ToArray()
            : new string[0];

        public static void Save(string name, string json)
        {
            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(FilePath(name), json);
        }

        public static string Load(string name)
        {
            string path = FilePath(name);
            return File.Exists(path) ? File.ReadAllText(path) : "null";
        }

        private static string FilePath(string name)
        {
            string safe = new string((name ?? "").Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == ' ').Take(60).ToArray()).Trim();
            if (safe.Length == 0) safe = "Программа";
            return Path.Combine(DirectoryPath, safe + ".json");
        }
    }
}
