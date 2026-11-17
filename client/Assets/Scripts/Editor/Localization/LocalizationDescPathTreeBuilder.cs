using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;

namespace Game.Editor.Localization
{
    internal static class LocalizationDescPathTreeBuilder
    {
        const string UncategorizedFolderName = "未分类";

        public static void Build(AdvancedDropdownItem root, IReadOnlyList<LocalizationCatalogEntry> entries)
        {
            var rootNode = new FolderNode();
            var rootEntries = new List<LocalizationCatalogEntry>();

            for (int i = 0; i < entries.Count; i++)
            {
                LocalizationCatalogEntry entry = entries[i];
                if (!entry.TryGetDescSegments(out string[] segments))
                {
                    rootEntries.Add(entry);
                    continue;
                }

                if (segments.Length == 1)
                {
                    rootEntries.Add(entry);
                    continue;
                }

                FolderNode current = rootNode;
                for (int s = 0; s < segments.Length - 1; s++)
                {
                    string folderName = segments[s];
                    if (!current.Children.TryGetValue(folderName, out FolderNode childNode))
                    {
                        childNode = new FolderNode();
                        current.Children[folderName] = childNode;
                    }

                    current = childNode;
                }

                current.Entries.Add(entry);
            }

            var rootGroups = new List<RootGroup>();
            foreach (KeyValuePair<string, FolderNode> pair in rootNode.Children)
            {
                rootGroups.Add(new RootGroup
                {
                    FolderName = pair.Key,
                    FolderNode = pair.Value,
                });
            }

            if (rootEntries.Count > 0)
            {
                rootGroups.Add(new RootGroup
                {
                    FolderName = UncategorizedFolderName,
                    RootEntries = rootEntries,
                });
            }

            rootGroups.Sort(CompareRootGroups);
            for (int i = 0; i < rootGroups.Count; i++)
            {
                RootGroup group = rootGroups[i];
                if (group.FolderNode != null)
                {
                    var folderItem = new AdvancedDropdownItem(group.FolderName);
                    root.AddChild(folderItem);
                    AddFolderNode(folderItem, group.FolderNode);
                }
                else
                {
                    AddRootEntries(root, group.RootEntries);
                }
            }
        }

        static void AddFolderNode(AdvancedDropdownItem parent, FolderNode node)
        {
            AddFolderEntries(parent, node.Entries);

            var childGroups = new List<RootGroup>();
            foreach (KeyValuePair<string, FolderNode> pair in node.Children)
            {
                childGroups.Add(new RootGroup
                {
                    FolderName = pair.Key,
                    FolderNode = pair.Value,
                });
            }

            childGroups.Sort(CompareRootGroups);
            for (int i = 0; i < childGroups.Count; i++)
            {
                RootGroup group = childGroups[i];
                var folderItem = new AdvancedDropdownItem(group.FolderName);
                parent.AddChild(folderItem);
                AddFolderNode(folderItem, group.FolderNode);
            }
        }

        static void AddFolderEntries(AdvancedDropdownItem parent, List<LocalizationCatalogEntry> entries)
        {
            entries.Sort(CompareEntriesByKey);
            for (int i = 0; i < entries.Count; i++)
                parent.AddChild(CreateLeafItem(entries[i]));
        }

        static void AddRootEntries(AdvancedDropdownItem root, List<LocalizationCatalogEntry> entries)
        {
            if (entries.Count == 0)
                return;

            entries.Sort(CompareEntriesByKey);
            var uncategorizedFolder = new AdvancedDropdownItem(UncategorizedFolderName);
            for (int i = 0; i < entries.Count; i++)
                uncategorizedFolder.AddChild(CreateLeafItem(entries[i]));

            root.AddChild(uncategorizedFolder);
        }

        private static LocalizationKeyDropdownItem CreateLeafItem(LocalizationCatalogEntry entry)
        {
            string pathLabel = entry.GetDescPathLabel();
            if (!string.IsNullOrEmpty(pathLabel))
            {
                string leafName = entry.GetDescLeafName();
                string label = !string.IsNullOrEmpty(entry.ZhCn) && entry.ZhCn != leafName
                    ? $"{leafName}  {entry.ZhCn}  ({entry.Key})"
                    : $"{leafName}  ({entry.Key})";
                return new LocalizationKeyDropdownItem(entry.Key, label, pathLabel);
            }

            if (!string.IsNullOrEmpty(entry.ZhCn))
                return new LocalizationKeyDropdownItem(entry.Key, $"{entry.ZhCn}  ({entry.Key})", entry.ZhCn);

            return new LocalizationKeyDropdownItem(entry.Key, entry.Key, entry.Key);
        }

        private static int CompareEntriesByKey(LocalizationCatalogEntry left, LocalizationCatalogEntry right)
        {
            return StringComparer.Ordinal.Compare(left.Key, right.Key);
        }

        private static int CompareRootGroups(RootGroup left, RootGroup right)
        {
            return StringComparer.Ordinal.Compare(left.FolderName, right.FolderName);
        }

        sealed class FolderNode
        {
            public Dictionary<string, FolderNode> Children { get; } = new(StringComparer.Ordinal);
            public List<LocalizationCatalogEntry> Entries { get; } = new();
        }

        sealed class RootGroup
        {
            public string FolderName;
            public FolderNode FolderNode;
            public List<LocalizationCatalogEntry> RootEntries;
        }
    }
}
