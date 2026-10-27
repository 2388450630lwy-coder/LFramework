using System;
using System.Collections.Generic;

namespace Game.Editor.Localization
{
    public readonly struct LocalizationCatalogEntry
    {
        public int Id { get; }
        public string Key { get; }
        public string Desc { get; }
        public string ZhCn { get; }

        public LocalizationCatalogEntry(int id, string key, string desc, string zhCn)
        {
            Id = id;
            Key = key ?? string.Empty;
            Desc = desc ?? string.Empty;
            ZhCn = zhCn ?? string.Empty;
        }

        public bool TryGetDescSegments(out string[] segments)
        {
            segments = null;
            if (string.IsNullOrWhiteSpace(Desc))
                return false;

            string[] rawSegments = Desc.Split('/');
            var parsedSegments = new List<string>(rawSegments.Length);
            for (int i = 0; i < rawSegments.Length; i++)
            {
                string segment = rawSegments[i].Trim();
                if (segment.Length > 0)
                    parsedSegments.Add(segment);
            }

            if (parsedSegments.Count == 0)
                return false;

            segments = parsedSegments.ToArray();
            return true;
        }

        public string GetDescLeafName()
        {
            if (!TryGetDescSegments(out string[] segments))
                return string.Empty;

            return segments[segments.Length - 1];
        }

        public string GetDescPathLabel()
        {
            if (!TryGetDescSegments(out string[] segments))
                return string.Empty;

            return string.Join(" / ", segments);
        }

        public string GetDisplayLabel()
        {
            string pathLabel = GetDescPathLabel();
            if (!string.IsNullOrEmpty(pathLabel))
                return $"{pathLabel}  (#{Id})";

            if (!string.IsNullOrEmpty(ZhCn))
                return $"{ZhCn}  (#{Id})";

            if (!string.IsNullOrEmpty(Key))
                return $"{Key}  (#{Id})";

            return $"#{Id}";
        }

        public string GetSearchText()
        {
            return $"{Id} {Key} {Desc} {ZhCn} {GetDescPathLabel()}".Replace('/', ' ');
        }
    }
}
