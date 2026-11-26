using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Game.Editor
{
    [CustomPropertyDrawer(typeof(RedDotPathSelectorAttribute))]
    public sealed class RedDotPathSelectorDrawer : PropertyDrawer
    {
        private const string NoneLabel = "— None —";
        private const string RedDotPathsTypeName = "Game.Core.RedDotPaths";
        private const BindingFlags PathFieldFlags = BindingFlags.Public | BindingFlags.Static;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Unity 里 int 和 long 都序列化成 Integer。
            if (property.propertyType != SerializedPropertyType.Integer)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            long currentHash = property.longValue;
            string currentLabel = GetLabel(currentHash);
            Rect labelRect = new Rect(position.x, position.y, EditorGUIUtility.labelWidth, position.height);
            Rect fieldRect = new Rect(position.x + EditorGUIUtility.labelWidth, position.y,
                position.width - EditorGUIUtility.labelWidth, position.height);

            EditorGUI.PrefixLabel(labelRect, label);
            if (!EditorGUI.DropdownButton(fieldRect, new GUIContent(currentLabel), FocusType.Keyboard))
                return;

            RedDotPathDropdown dropdown = new RedDotPathDropdown(new AdvancedDropdownState(), currentHash,
                selectedHash =>
                {
                    property.longValue = selectedHash;
                    property.serializedObject.ApplyModifiedProperties();
                });
            dropdown.Show(fieldRect);
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        private static string GetLabel(long hash)
        {
            if (hash == 0L)
                return NoneLabel;

            Type type = FindRedDotPathsType();
            if (type == null)
                return FormatUnknown(hash);

            foreach (FieldInfo field in type.GetFields(PathFieldFlags))
            {
                if (!IsPathConstant(field))
                    continue;

                long fieldHash = (long)field.GetValue(null);
                if (fieldHash == hash)
                    return field.Name;
            }

            return FormatUnknown(hash);
        }

        private static string FormatUnknown(long hash)
        {
            return $"Unknown (0x{hash:X16})";
        }

        private static Type FindRedDotPathsType()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(RedDotPathsTypeName);
                if (type != null)
                    return type;
            }

            return null;
        }

        private static bool IsPathConstant(FieldInfo field)
        {
            return field.FieldType == typeof(long) && field.IsLiteral;
        }

        /// <summary>
        /// AdvancedDropdownItem.id 只有 int 宽度，用列表索引作为 id，选中后再查 hash。
        /// </summary>
        private sealed class RedDotPathDropdown : AdvancedDropdown
        {
            private const string DropdownTitle = "RedDot Paths";
            private const float MinDropdownWidth = 300f;
            private const float MinDropdownHeight = 400f;

            private readonly long _currentHash;
            private readonly Action<long> _onSelected;
            private List<PathItem> _items;

            public RedDotPathDropdown(AdvancedDropdownState state, long currentHash, Action<long> onSelected)
                : base(state)
            {
                _currentHash = currentHash;
                _onSelected = onSelected;
                minimumSize = new Vector2(MinDropdownWidth, MinDropdownHeight);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                AdvancedDropdownItem root = new AdvancedDropdownItem(DropdownTitle);
                _items = new List<PathItem>();
                _items.Add(new PathItem { Name = NoneLabel, Hash = 0L });
                AdvancedDropdownItem none = new AdvancedDropdownItem(NoneLabel) { id = 0 };
                root.AddChild(none);

                Type type = FindRedDotPathsType();
                if (type == null)
                    return root;

                List<PathItem> fields = type.GetFields(PathFieldFlags)
                    .Where(IsPathConstant)
                    .Select(field => new PathItem { Name = field.Name, Hash = (long)field.GetValue(null) })
                    .OrderBy(item => item.Name.Split('_').Length)
                    .ThenBy(item => item.Name)
                    .ToList();
                Dictionary<string, AdvancedDropdownItem> nodeMap = new Dictionary<string, AdvancedDropdownItem>();
                foreach (PathItem item in fields)
                    AddPathLeaf(root, nodeMap, item);

                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item)
            {
                if (item.id < 0 || item.id >= _items.Count)
                    return;

                _onSelected?.Invoke(_items[item.id].Hash);
            }

            private void AddPathLeaf(AdvancedDropdownItem root, Dictionary<string, AdvancedDropdownItem> nodeMap,
                PathItem item)
            {
                string[] parts = item.Name.Split('_');
                AdvancedDropdownItem parent = root;
                for (int index = 0; index < parts.Length - 1; index++)
                {
                    string key = string.Join("_", parts, 0, index + 1);
                    if (!nodeMap.TryGetValue(key, out AdvancedDropdownItem child))
                    {
                        child = new AdvancedDropdownItem(parts[index]);
                        parent.AddChild(child);
                        nodeMap[key] = child;
                    }

                    parent = child;
                }

                int itemIndex = _items.Count;
                _items.Add(item);
                string leafLabel = $"{parts[parts.Length - 1]}   ({item.Name})";
                AdvancedDropdownItem leaf = new AdvancedDropdownItem(leafLabel) { id = itemIndex };
                if (item.Hash == _currentHash)
                    leaf.enabled = false;

                parent.AddChild(leaf);
            }

            private sealed class PathItem
            {
                public string Name;
                public long Hash;
            }
        }
    }
}
