using System;
using System.Collections.Generic;
using System.Linq;

namespace Sprint2.Programming.Help
{
    public static partial class BlockHelpCatalog
    {
        private const int MaximumQueryLength = 128;
        private static readonly IReadOnlyList<BlockHelpEntry> entries = BuildEntries();
        private static readonly Dictionary<string, BlockHelpEntry> byType = entries
            .ToDictionary(entry => entry.Type, StringComparer.Ordinal);
        private static readonly IReadOnlyList<string> categories = Array.AsReadOnly(entries
            .Select(entry => entry.Category).Distinct(StringComparer.Ordinal).ToArray());

        public static IReadOnlyList<BlockHelpEntry> All => entries;
        public static IReadOnlyList<string> Categories => categories;

        public static bool TryGet(string type, out BlockHelpEntry entry)
        {
            entry = null;
            return type != null && byType.TryGetValue(type, out entry);
        }

        public static IReadOnlyList<BlockHelpEntry> Search(string query, string category)
        {
            query = query ?? string.Empty;
            if (query.Length > MaximumQueryLength) query = query.Substring(0, MaximumQueryLength);
            string[] words = Normalize(query).Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.Ordinal).ToArray();
            string phrase = string.Join(" ", words);
            string filter = Normalize(category).Trim();
            var matches = new List<(BlockHelpEntry Entry, int Score, int Order)>();
            for (int index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];
                if (filter.Length != 0 && Normalize(entry.Category) != filter) continue;
                int score = Score(entry, words, phrase);
                if (score >= 0) matches.Add((entry, score, index));
            }
            matches.Sort((left, right) => left.Score != right.Score
                ? right.Score.CompareTo(left.Score) : left.Order.CompareTo(right.Order));
            return Array.AsReadOnly(matches.Select(match => match.Entry).ToArray());
        }

        private static int Score(BlockHelpEntry entry, string[] words, string phrase)
        {
            if (words.Length == 0) return 0;
            string title = Normalize(entry.Title);
            string type = Normalize(entry.Type);
            string summary = Normalize(entry.Summary);
            string usage = Normalize(entry.Usage);
            int score = 0;
            foreach (string word in words)
            {
                if (title == word) score += 120;
                else if (type == word) score += 110;
                else if (title.Contains(word)) score += 40;
                else if (type.Contains(word)) score += 35;
                else if (summary.Contains(word)) score += 8;
                else if (usage.Contains(word)) score += 5;
                else return -1;
            }
            if (title == phrase || type == phrase) score += 1000;
            else if (title.StartsWith(phrase, StringComparison.Ordinal)) score += 80;
            else if (title.Contains(phrase)) score += 50;
            return score;
        }

        private static string Normalize(string value) => (value ?? string.Empty).ToLowerInvariant().Replace('ё', 'е');

        private static IReadOnlyList<BlockHelpEntry> BuildEntries()
        {
            var result = new List<BlockHelpEntry>();
            AddMovement(result);
            AddObjects(result);
            AddValues(result);
            AddLogic(result);
            return result.AsReadOnly();
        }
    }
}
