using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Programming.Help
{
    public sealed class BlockHelpPreferences
    {
        public const string Key = "Sprint2.BlockHelp.Favorites.v1";
        private readonly HashSet<string> favorites = new(StringComparer.Ordinal);

        [Serializable]
        private sealed class SavedFavorites
        {
            public string[] types = Array.Empty<string>();
        }

        public bool Contains(string type) => type != null && favorites.Contains(type);

        public void Load()
        {
            favorites.Clear();
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return;
            SavedFavorites saved;
            try { saved = JsonUtility.FromJson<SavedFavorites>(json); }
            catch (ArgumentException) { return; }
            if (saved?.types == null) return;
            foreach (string type in saved.types)
                if (BlockHelpCatalog.TryGet(type, out _)) favorites.Add(type);
        }

        public void Toggle(string type)
        {
            if (!BlockHelpCatalog.TryGet(type, out _)) return;
            if (!favorites.Remove(type)) favorites.Add(type);
            var sorted = new List<string>(favorites);
            sorted.Sort(StringComparer.Ordinal);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new SavedFavorites { types = sorted.ToArray() }));
            PlayerPrefs.Save();
        }
    }
}
