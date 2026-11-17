using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Game.Editor.Localization
{
    sealed class LocalizationKeyDropdown : AdvancedDropdown
    {
        readonly IReadOnlyList<LocalizationCatalogEntry> _entries;
        readonly Action<string> _onSelected;

        public LocalizationKeyDropdown(
            AdvancedDropdownState state,
            IReadOnlyList<LocalizationCatalogEntry> entries,
            Action<string> onSelected)
            : base(state)
        {
            _entries = entries;
            _onSelected = onSelected;
            minimumSize = new Vector2(360f, 320f);
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem("Localization");
            root.AddChild(new LocalizationKeyDropdownItem(string.Empty, "(无)"));
            LocalizationDescPathTreeBuilder.Build(root, _entries);
            return root;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (item is LocalizationKeyDropdownItem keyItem)
                _onSelected?.Invoke(keyItem.Key);
        }
    }

    sealed class LocalizationKeyDropdownItem : AdvancedDropdownItem
    {
        public string Key { get; }

        public LocalizationKeyDropdownItem(string key, string displayName, string pathLabel = null)
            : base(BuildItemName(displayName, pathLabel))
        {
            Key = key;
        }

        static string BuildItemName(string displayName, string pathLabel)
        {
            if (string.IsNullOrEmpty(pathLabel))
                return displayName;

            return $"{displayName}  [{pathLabel}]";
        }
    }
}
