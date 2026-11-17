using System.Collections.Generic;
using System.IO;
using Game.Editor.Luban;
using Luban.SimpleJSON;

namespace Game.Editor.Localization
{
    internal static class LocalizationKeyCatalog
    {
        const string JsonFileName = "tblocalization.json";

        static readonly List<LocalizationCatalogEntry> Entries = new();
        static long _lastWriteTicks;

        public static IReadOnlyList<LocalizationCatalogEntry> GetEntries()
        {
            RefreshIfNeeded();
            return Entries;
        }

        public static bool TryGetEntry(string key, out LocalizationCatalogEntry entry)
        {
            RefreshIfNeeded();
            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Key == key)
                {
                    entry = Entries[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        public static void InvalidateCache()
        {
            _lastWriteTicks = 0;
            Entries.Clear();
        }

        static void RefreshIfNeeded()
        {
            string jsonPath = Path.Combine(LubanPathSettings.OutputDataDir, JsonFileName);
            if (!File.Exists(jsonPath))
            {
                Entries.Clear();
                _lastWriteTicks = 0;
                return;
            }

            long writeTicks = File.GetLastWriteTimeUtc(jsonPath).Ticks;
            if (writeTicks == _lastWriteTicks && Entries.Count > 0)
                return;

            Entries.Clear();
            JSONNode root = JSON.Parse(File.ReadAllText(jsonPath));
            if (root == null || !root.IsArray)
            {
                _lastWriteTicks = writeTicks;
                return;
            }

            foreach (JSONNode row in root.Children)
            {
                string key = row["Key"];
                if (string.IsNullOrEmpty(key))
                    continue;

                Entries.Add(new LocalizationCatalogEntry(key, row["Desc"], row["ZhCn"]));
            }

            Entries.Sort((left, right) => System.StringComparer.Ordinal.Compare(left.Key, right.Key));
            _lastWriteTicks = writeTicks;
        }
    }
}
