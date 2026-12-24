using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Game.Core.UI.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.UI.Gui
{
    internal sealed class GuiIndexBindingGenerator : IPreprocessBuildWithReport
    {
        private static readonly HashSet<string> PendingPrefabs = new(StringComparer.Ordinal);

        public int callbackOrder => 0;

        [InitializeOnLoadMethod]
        private static void RegisterPrefabSync()
        {
            PrefabStage.prefabSaved += root => QueueSync(PrefabStageUtility.GetPrefabStage(root)?.assetPath);
            PrefabUtility.prefabInstanceApplied += root => QueueSync(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root));
        }

        private static void QueueSync(string path)
        {
            if (string.IsNullOrEmpty(path) || !PendingPrefabs.Add(path))
                return;

            // 等本次保存和资源导入结束后，再读取已保存的节点路径。
            EditorApplication.delayCall += () =>
            {
                PendingPrefabs.Remove(path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    return;

                foreach (GUIBinding binding in prefab.GetComponentsInChildren<GUIBinding>(true))
                {
                    try
                    {
                        Type type = GetGuiType(binding);
                        string source = File.ReadAllText(GetScriptPath(type));
                        if (BuildSource(binding, type, source) != source)
                            Generate(binding);
                    }
                    catch (BuildFailedException exception)
                    {
                        Debug.LogWarning($"[GUIBinding] {path} 未同步：{exception.Message}", binding);
                    }
                }
            };
        }

        [InitializeOnLoadMethod]
        private static void RegisterBundleProcessing()
        {
            var callbacks = ContentPipeline.BuildCallbacks;
            var previous = callbacks.PostDependencyCallback;
            callbacks.PostDependencyCallback = (parameters, data) =>
            {
                bool hasBindings = false;
                foreach (var pair in data.AssetInfo)
                {
                    string path = AssetDatabase.GUIDToAssetPath(pair.Key);
                    if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var component = prefab != null ? prefab.GetComponentInChildren<GUIBinding>(true) : null;
                    if (component == null)
                        continue;

                    // SBP 显式列出 Prefab 内的对象，仅设置 DontSaveInBuild 仍会尝试写入组件。
                    hasBindings = true;
                    var info = pair.Value;
                    info.includedObjects.RemoveAll(id => ObjectIdentifier.ToObject(id) is GUIBinding);
                    string scriptPath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(component));
                    var script = AssetDatabase.GUIDFromAssetPath(scriptPath);
                    info.referencedObjects.RemoveAll(id => id.guid == script);
                }

                if (hasBindings)
                    Validate();

                return previous?.Invoke(parameters, data) ?? ReturnCode.Success;
            };
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            Validate();
        }

        public static Type GetGuiType(GUIBinding binding)
        {
            Type match = null;
            foreach (Type type in TypeCache.GetTypesDerivedFrom<BaseGUI>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters || type.IsNested)
                    continue;
                if (type.FullName == binding.GuiClass)
                    return type;
                if (type.Name != binding.GuiClass)
                    continue;
                if (match != null)
                    throw new BuildFailedException($"{binding.GuiClass} 有多个同名类型，请填写包含命名空间的完整类名。");
                match = type;
            }

            return match ?? throw new BuildFailedException($"{binding.name} 未找到对应的 GUI 类 {binding.GuiClass}。");
        }

        public static bool Generate(GUIBinding selected)
        {
            var changes = GetChanges(selected);
            foreach (var change in changes)
            {
                File.WriteAllText(change.Key, change.Value.source, change.Value.encoding);
                AssetDatabase.ImportAsset(change.Key);
                Debug.Log($"[GUIBinding] 已更新 {change.Key}");
            }

            return changes.Count != 0;
        }

        public static void Validate(GUIBinding selected = null)
        {
            foreach (string path in GetChanges(selected).Keys)
                throw new BuildFailedException($"{path} 绑定已过期，请在 GUIBinding 中点击「生成绑定」。");
        }

        private static Dictionary<string, (string source, Encoding encoding)> GetChanges(GUIBinding selected)
        {
            Type selectedType = selected != null ? GetGuiType(selected) : null;
            var sources = new Dictionary<Type, (string path, string text, Encoding encoding)>();
            var results = new Dictionary<Type, string>();

            string GenerateSource(GUIBinding binding, Type type)
            {
                if (!sources.TryGetValue(type, out var source))
                {
                    string path = GetScriptPath(type);
                    using var reader = new StreamReader(path, new UTF8Encoding(false), true);
                    string text = reader.ReadToEnd();
                    source = (path, text, reader.CurrentEncoding);
                    sources.Add(type, source);
                }

                return BuildSource(binding, type, source.text);
            }

            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (selected == null && stage != null && stage.scene.isDirty)
            {
                var savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(stage.assetPath);
                string GetSource(GUIBinding item) => GenerateSource(item, GetGuiType(item));
                var current = stage.prefabContentsRoot.GetComponentsInChildren<GUIBinding>(true).Select(GetSource);
                if (savedPrefab == null ||
                    !current.SequenceEqual(savedPrefab.GetComponentsInChildren<GUIBinding>(true).Select(GetSource)))
                    throw new BuildFailedException($"请先保存 {stage.assetPath} 再生成或校验绑定。");
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                foreach (GUIBinding binding in prefab.GetComponentsInChildren<GUIBinding>(true))
                {
                    if (selectedType != null && binding.GuiClass != selectedType.Name && binding.GuiClass != selectedType.FullName)
                        continue;

                    Type type = GetGuiType(binding);
                    string source = GenerateSource(binding, type);
                    if (results.TryGetValue(type, out string previous) && previous != source)
                        throw new BuildFailedException($"{path} 中的 {binding.GuiClass} 与其他同类界面的绑定路径或组件不一致。");

                    results[type] = source;
                }
            }

            if (selected != null)
            {
                string current = GenerateSource(selected, selectedType);
                if (!results.TryGetValue(selectedType, out string saved) || current != saved)
                    throw new BuildFailedException($"请先保存 {selected.GuiClass} 预制体再生成或校验绑定。");
            }

            var changes = new Dictionary<string, (string source, Encoding encoding)>();
            foreach (var result in results)
            {
                var original = sources[result.Key];
                if (result.Value != original.text)
                    changes.Add(original.path, (result.Value, original.encoding));
            }

            return changes;
        }

        private static string GetScriptPath(Type type)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{type.Name} t:MonoScript", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != type.Name)
                    continue;

                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script != null && script.GetClass() == type)
                    return path;
            }

            throw new BuildFailedException($"未找到与 {type.FullName} 对应的 {type.Name}.cs。");
        }

        private static string BuildSource(GUIBinding binding, Type type, string source)
        {
            var fields = GetRegion(source, type, "fields");
            var find = GetRegion(source, type, "find");
            if (fields.end > find.start)
                throw new BuildFailedException($"{type.Name}.cs 的绑定生成区域顺序不正确。");

            string originalFields = source[fields.start..fields.end];
            string newline = source.Contains("\r\n") ? "\r\n" : "\n";
            var declarations = new StringBuilder();
            var assignments = new StringBuilder();
            assignments.Append("            if (Transform == null)").Append(newline);
            assignments.Append("                return;").Append(newline);
            if (binding.Entries.Count > 0)
                assignments.Append(newline);

            var names = new HashSet<string>(StringComparer.Ordinal);
            using var provider = new Microsoft.CSharp.CSharpCodeProvider();
            foreach (var entry in binding.Entries.OrderBy(item => item.FieldName, StringComparer.Ordinal))
            {
                string name = entry.FieldName;
                if (string.IsNullOrEmpty(name) || !provider.IsValidIdentifier(name) || name[0] == '@' || name == type.Name)
                    throw new BuildFailedException($"{type.Name} 绑定名称无效：{name}");
                if (!names.Add(name))
                    throw new BuildFailedException($"{type.Name} 绑定名称重复：{name}");
                if (entry.Target == null || entry.Target is GUIBinding)
                    throw new BuildFailedException($"{type.Name}.{name} 缺少可用的组件引用。");

                Transform target = entry.Target is GameObject go ? go.transform : ((Component)entry.Target).transform;
                if (!target.IsChildOf(binding.transform))
                    throw new BuildFailedException($"{name} 引用了当前 GUI 以外的对象。");

                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                                           BindingFlags.Instance | BindingFlags.Static;
                FieldInfo field = type.GetField(name, flags);
                if (type.GetMember(name, flags).Length != 0 &&
                    (field == null || field.DeclaringType != type || !Regex.IsMatch(originalFields, $@"\b{name}\s*;")))
                    throw new BuildFailedException($"{type.Name}.{name} 与已有成员重名。");

                Type component = field != null && field.FieldType.IsInstanceOfType(entry.Target)
                    ? field.FieldType : entry.Target.GetType();
                bool inScope = component.Namespace == type.Namespace || source.Contains($"using {component.Namespace};");
                string typeName = !component.IsNested && inScope
                    ? component.Name : "global::" + component.FullName.Replace('+', '.');
                declarations.Append($"        public {typeName} {name};").Append(newline);
                string value = GetValue(entry, component, typeName, binding.transform, target);
                assignments.Append($"            {name} = {value};").Append(newline);
            }

            return source[..fields.start] + declarations + source[fields.end..find.start] + assignments + source[find.end..];
        }

        private static (int start, int end) GetRegion(string source, Type type, string label)
        {
            string begin = $"// <auto-generated {label} begin>";
            string end = $"// <auto-generated {label} end>";
            int first = source.IndexOf(begin, StringComparison.Ordinal);
            int last = source.IndexOf(end, StringComparison.Ordinal);
            if (first < 0 || last <= first || first != source.LastIndexOf(begin, StringComparison.Ordinal) ||
                last != source.LastIndexOf(end, StringComparison.Ordinal))
                throw new BuildFailedException($"{type.Name}.cs 缺少唯一的 {label} 生成区域，已停止写入。");

            int start = source.IndexOf('\n', first) + 1;
            int stop = source.LastIndexOf('\n', last) + 1;
            if (start == 0 || start > stop)
                throw new BuildFailedException($"{type.Name}.cs 的 {label} 标记必须独占一行。");

            return (start, stop);
        }

        private static string GetValue(GUIBinding.Entry entry, Type type, string typeName, Transform root, Transform target)
        {
            string path = AnimationUtility.CalculateTransformPath(target, root);
            if (target != root && root.Find(path) != target)
                throw new BuildFailedException($"{entry.FieldName} 无法通过路径 {path} 找到所选节点，请检查重名或斜杠。");

            path = path.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
            if (type == typeof(GameObject))
                return target == root ? "Transform.gameObject" : $"Transform.FindGameObject(\"{path}\")";

            string node = target == root ? "Transform" : $"Transform.Find(\"{path}\")";
            if (type == typeof(Transform))
                return node;

            if (target.GetComponent(type) == entry.Target)
                return target == root ? $"Transform.GetComponent<{typeName}>()"
                    : $"Transform.FindComponent<{typeName}>(\"{path}\")";

            int index = Array.IndexOf(target.GetComponents(type), entry.Target);
            return $"{node}.GetComponents<{typeName}>()[{index}]";
        }
    }
}
