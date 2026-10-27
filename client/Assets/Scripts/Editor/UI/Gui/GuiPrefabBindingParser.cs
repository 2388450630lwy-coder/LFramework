using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UIComponents;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor.UI.Gui
{
    internal static class GuiPrefabBindingParser
    {
        private static readonly Regex TagNameRegex = new(
            @"^(?:\[(\w+)\])+(?<suffix>.+)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static Dictionary<string, Type> _componentTypeMap;

        [InitializeOnLoadMethod]
        private static void ResetComponentTypeCache()
        {
            _componentTypeMap = null;
        }

        public static List<GuiPrefabBinding> CollectBindings(Transform root)
        {
            var bindings = new List<GuiPrefabBinding>();
            CollectBindingsRecursive(root, root, bindings);
            bindings.Sort((a, b) => string.CompareOrdinal(a.FieldName, b.FieldName));
            return bindings;
        }

        private static void CollectBindingsRecursive(Transform root, Transform current, List<GuiPrefabBinding> bindings)
        {
            TryAddBinding(root, current, bindings);
            for (int i = 0; i < current.childCount; i++)
                CollectBindingsRecursive(root, current.GetChild(i), bindings);
        }

        private static void TryAddBinding(Transform root, Transform current, List<GuiPrefabBinding> bindings)
        {
            if (!TryParseTaggedName(current.name, out string componentTag, out string suffix))
                return;

            if (!TryResolveComponentType(componentTag, current, out Type componentType))
            {
                Debug.LogWarning($"[GuiPrefabBindingParser] 未识别的组件标签 [{componentTag}]：{GetHierarchyPath(root, current)}");
                return;
            }

            string fieldName = BuildFieldName(componentTag, suffix);
            bindings.Add(new GuiPrefabBinding
            {
                FieldName = fieldName,
                ComponentTag = componentTag,
                ComponentType = componentType,
                HierarchyPath = GetHierarchyPath(root, current),
                GameObjectName = current.name,
            });
        }

        public static bool TryParseTaggedName(string gameObjectName, out string componentTag, out string suffix)
        {
            componentTag = null;
            suffix = null;
            if (string.IsNullOrEmpty(gameObjectName) || !gameObjectName.StartsWith("[", StringComparison.Ordinal))
                return false;

            Match match = TagNameRegex.Match(gameObjectName);
            if (!match.Success)
                return false;

            suffix = match.Groups["suffix"].Value;
            if (string.IsNullOrEmpty(suffix))
                return false;

            var tags = new List<string>();
            int index = 0;
            while (index < gameObjectName.Length && gameObjectName[index] == '[')
            {
                int closeIndex = gameObjectName.IndexOf(']', index + 1);
                if (closeIndex < 0)
                    return false;

                tags.Add(gameObjectName.Substring(index + 1, closeIndex - index - 1));
                index = closeIndex + 1;
            }

            componentTag = tags[tags.Count - 1];
            return true;
        }

        private static string BuildFieldName(string componentTag, string suffix)
        {
            if (TryGetBuiltinFieldPrefix(componentTag, out string prefix))
                return prefix + suffix;

            return componentTag + suffix;
        }

        public static string GetHierarchyPathForBinding(Transform root, Transform target)
        {
            return GetHierarchyPath(root, target);
        }

        public static bool TryResolveBindingComponent(string componentTag, Transform transform, out Type componentType)
        {
            return TryResolveComponentType(componentTag, transform, out componentType);
        }

        private static string GetHierarchyPath(Transform root, Transform target)
        {
            if (target == root)
                return string.Empty;

            var segments = new List<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                segments.Add(current.name);
                current = current.parent;
            }

            if (current != root)
                return target.name;

            segments.Reverse();
            return string.Join("/", segments);
        }

        private static bool TryGetBuiltinFieldPrefix(string componentTag, out string prefix)
        {
            switch (componentTag.ToLowerInvariant())
            {
                case "button":
                    prefix = "Btn";
                    return true;
                case "toggle":
                    prefix = "Toggle";
                    return true;
                case "image":
                    prefix = "Img";
                    return true;
                case "input":
                    prefix = "Input";
                    return true;
                case "text":
                    prefix = "Txt";
                    return true;
                case "tmp":
                    prefix = "Tmp";
                    return true;
                case "transform":
                    prefix = "Trans";
                    return true;
                case "gameobject":
                    prefix = "Obj";
                    return true;
                default:
                    prefix = null;
                    return false;
            }
        }

        private static bool TryResolveComponentType(string componentTag, Transform transform, out Type componentType)
        {
            switch (componentTag.ToLowerInvariant())
            {
                case "button":
                    componentType = typeof(Button);
                    return transform.GetComponent(componentType) != null;
                case "toggle":
                    componentType = typeof(Toggle);
                    return transform.GetComponent(componentType) != null;
                case "image":
                    componentType = typeof(Image);
                    return transform.GetComponent(componentType) != null;
                case "input":
                    componentType = ResolveInputFieldType(transform);
                    return transform.GetComponent(componentType) != null;
                case "text":
                    componentType = ResolveTextType(transform);
                    return transform.GetComponent(componentType) != null;
                case "tmp":
                    componentType = typeof(TMP_Text);
                    return transform.GetComponent(componentType) != null;
                case "transform":
                    componentType = typeof(Transform);
                    return true;
                case "gameobject":
                    componentType = typeof(GameObject);
                    return true;
                default:
                    return TryResolveCustomComponentType(componentTag, transform, out componentType);
            }
        }

        private static bool TryResolveCustomComponentType(string componentTag, Transform transform, out Type componentType)
        {
            componentType = null;
            Component[] components = transform.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null)
                    continue;

                Type type = component.GetType();
                if (string.Equals(type.Name, componentTag, StringComparison.Ordinal))
                {
                    componentType = type;
                    return true;
                }
            }

            Type cachedType = FindComponentTypeByName(componentTag);
            if (cachedType != null && transform.GetComponent(cachedType) != null)
            {
                componentType = cachedType;
                return true;
            }

            return false;
        }

        private static Type FindComponentTypeByName(string typeName)
        {
            Dictionary<string, Type> map = GetComponentTypeMap();
            map.TryGetValue(typeName, out Type type);
            return type;
        }

        private static Dictionary<string, Type> GetComponentTypeMap()
        {
            if (_componentTypeMap != null)
                return _componentTypeMap;

            _componentTypeMap = new Dictionary<string, Type>(StringComparer.Ordinal);
            TypeCache.TypeCollection types = TypeCache.GetTypesDerivedFrom<Component>();
            for (int i = 0; i < types.Count; i++)
            {
                Type type = types[i];
                if (type == null || string.IsNullOrEmpty(type.Name))
                    continue;

                if (!_componentTypeMap.ContainsKey(type.Name))
                    _componentTypeMap.Add(type.Name, type);
            }

            return _componentTypeMap;
        }

        private static Type ResolveInputFieldType(Transform transform)
        {
            if (transform.GetComponent<UITmpInputField>() != null)
                return typeof(UITmpInputField);

            if (transform.GetComponent<TMP_InputField>() != null)
                return typeof(TMP_InputField);

            return typeof(InputField);
        }

        private static Type ResolveTextType(Transform transform)
        {
            if (transform.GetComponent<UITmp>() != null)
                return typeof(UITmp);

            if (transform.GetComponent<TextMeshProUGUI>() != null)
                return typeof(TextMeshProUGUI);

            return typeof(Text);
        }
    }
}
