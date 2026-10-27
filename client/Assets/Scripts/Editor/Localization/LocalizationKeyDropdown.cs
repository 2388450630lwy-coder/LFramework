using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Game.Editor.Localization
{
    sealed class LocalizationKeyDropdown : AdvancedDropdown
    {
        readonly IReadOnlyList<LocalizationCatalogEntry> _entries;
        readonly Action<int> _onSelected;

        public LocalizationKeyDropdown(
            AdvancedDropdownState state,
            IReadOnlyList<LocalizationCatalogEntry> entries,
            Action<int> onSelected)
            : base(state)
        {
            _entries = entries;
            _onSelected = onSelected;
            minimumSize = new Vector2(360f, 320f);
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem("Localization");
            root.AddChild(new LocalizationIdDropdownItem(0, "(无)"));
            LocalizationDescPathTreeBuilder.Build(root, _entries);
            return root;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (item is LocalizationIdDropdownItem idItem)
                _onSelected?.Invoke(idItem.Id);
        }
    }

    sealed class LocalizationIdDropdownItem : AdvancedDropdownItem
    {
        public int Id { get; }

        public LocalizationIdDropdownItem(int id, string displayName, string pathLabel = null)
            : base(BuildItemName(displayName, pathLabel))
        {
            Id = id;
        }

        static string BuildItemName(string displayName, string pathLabel)
        {
            if (string.IsNullOrEmpty(pathLabel))
                return displayName;

            return $"{displayName}  [{pathLabel}]";
        }
    }
}
