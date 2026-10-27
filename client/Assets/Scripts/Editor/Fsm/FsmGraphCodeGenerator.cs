using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    internal static class FsmGraphCodeGenerator
    {
        private const string GeneratedFolderName = "Generated";
        private const string UserFolderName = "User";
        private const string GenFolderName = "Gen";
        private const string DefaultAssemblyName = "Assembly-CSharp";

        public static bool TryGenerate(FsmGraphAsset asset, out string message)
        {
            message = string.Empty;
            if (asset == null)
            {
                message = "未选择图资源。";
                return false;
            }

            var errors = new List<string>();
            if (!FsmGraphValidator.Validate(asset, errors))
            {
                message = "图校验失败：\n" + string.Join("\n", errors);
                return false;
            }

            string ns = ResolveNamespace(asset);
            if (!IsValidNamespace(ns))
            {
                message = $"生成命名空间非法：{ns}";
                return false;
            }

            if (!TryResolveOwnerType(asset, ns, out _, out string ownerTypeDisplay, out string ownerClassName, errors))
            {
                message = string.Join("\n", errors);
                return false;
            }

            Dictionary<string, string> classNames = ResolveClassNames(asset, errors);
            if (!string.IsNullOrEmpty(ownerClassName) && classNames.ContainsValue(ownerClassName))
                errors.Add($"Owner 类名与状态类名冲突：{ownerClassName}");

            ValidateOwnerFields(asset, errors);

            if (errors.Count > 0)
            {
                message = string.Join("\n", errors);
                return false;
            }

            string assetPath = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(assetPath))
            {
                message = "图资源尚未保存到磁盘。";
                return false;
            }

            string assetDir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string generatedDir = $"{assetDir}/{GeneratedFolderName}";
            string userDir = $"{generatedDir}/{UserFolderName}";
            string genDir = $"{generatedDir}/{GenFolderName}";
            EnsureDirectory(userDir);
            EnsureDirectory(genDir);

            string factoryClassName = SanitizeIdentifier(asset.name) + "FsmFactory";
            string combinedGenFileName = SanitizeIdentifier(asset.name) + ".Gen.cs";
            int written = 0;
            int skippedUser = 0;
            int migratedUser = 0;
            bool includeOwner = ShouldGenerateOwner(asset, ns, ownerClassName);
            RenameUserFiles(userDir, asset, classNames, ownerClassName, includeOwner);

            if (includeOwner)
            {
                string ownerUserPath = $"{userDir}/{ownerClassName}.User.cs";
                if (!File.Exists(ownerUserPath))
                {
                    File.WriteAllText(ownerUserPath, FsmGraphCodeTemplates.BuildOwnerUserFile(ns, ownerClassName),
                        Encoding.UTF8);
                    written++;
                }
                else
                {
                    SyncExistingUserFile(ownerUserPath, ns, ownerTypeDisplay);
                    skippedUser++;
                }

                asset.OwnerClassName = ownerClassName;
                asset.OwnerTypeName = BuildProvisionalTypeName(ns, ownerClassName);
            }

            foreach (KeyValuePair<string, string> pair in classNames)
            {
                string nodeId = pair.Key;
                string className = pair.Value;
                if (!asset.TryGetNode(nodeId, out FsmGraphNodeData node))
                    continue;

                string userPath = $"{userDir}/{className}.User.cs";
                string legacyUserPath = $"{generatedDir}/{className}.User.cs";

                if (!File.Exists(userPath))
                {
                    if (File.Exists(legacyUserPath))
                    {
                        File.Move(legacyUserPath, userPath);
                        TryMoveMeta(legacyUserPath, userPath);
                        migratedUser++;
                    }
                    else
                    {
                        string userCode = FsmGraphCodeTemplates.BuildUserFile(ns, className, ownerTypeDisplay,
                            node.IsComposite);
                        File.WriteAllText(userPath, userCode, Encoding.UTF8);
                        written++;
                    }
                }
                else
                {
                    SyncExistingUserFile(userPath, ns, ownerTypeDisplay);
                    skippedUser++;
                    TryDeleteFileWithMeta(legacyUserPath);
                }

                TryDeleteFileWithMeta($"{genDir}/{className}.Gen.cs");
                TryDeleteFileWithMeta($"{generatedDir}/{className}.Gen.cs");
            }

            if (includeOwner)
            {
                TryDeleteFileWithMeta($"{genDir}/{ownerClassName}.Gen.cs");
                TryDeleteFileWithMeta($"{generatedDir}/{ownerClassName}.Gen.cs");
            }

            TryDeleteFileWithMeta($"{genDir}/{factoryClassName}.Gen.cs");
            TryDeleteFileWithMeta($"{generatedDir}/{factoryClassName}.Gen.cs");

            string combinedGenPath = $"{genDir}/{combinedGenFileName}";
            string combinedGenCode = FsmGraphCodeTemplates.BuildCombinedGenFile(ns, factoryClassName, ownerTypeDisplay,
                ownerClassName, includeOwner, asset, classNames);
            File.WriteAllText(combinedGenPath, combinedGenCode, Encoding.UTF8);
            written++;
            CleanupOldGenFiles(genDir, combinedGenFileName);
            SyncGeneratedUserNames(userDir, asset, classNames, ownerClassName, includeOwner);

            BindGeneratedTypes(asset, ns, classNames);
            asset.GeneratedNamespace = ns;
            asset.LastGeneratedSignature = ComputeEditSignature(asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            message =
                $"已生成 {written} 个文件：User→{userDir}，Gen→{combinedGenPath}" +
                $"（跳过 User {skippedUser}，迁移 User {migratedUser}）。工厂：{ns}.{factoryClassName}";
            return true;
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }

        private static void TryMoveMeta(string fromAssetPath, string toAssetPath)
        {
            string fromMeta = fromAssetPath + ".meta";
            string toMeta = toAssetPath + ".meta";
            if (!File.Exists(fromMeta))
                return;

            if (File.Exists(toMeta))
                File.Delete(fromMeta);
            else
                File.Move(fromMeta, toMeta);
        }

        public static string ComputeEditSignature(FsmGraphAsset asset)
        {
            if (asset == null)
                return string.Empty;

            var builder = new StringBuilder();
            builder.Append(asset.OwnerClassName).Append('\n');
            builder.Append(asset.OwnerTypeName).Append('\n');
            builder.Append(asset.GeneratedNamespace).Append('\n');
            builder.Append(asset.RootNodeId).Append('\n');

            if (asset.OwnerFields != null)
            {
                for (int i = 0; i < asset.OwnerFields.Count; i++)
                {
                    FsmGraphOwnerFieldData field = asset.OwnerFields[i];
                    if (field == null)
                        continue;

                    builder.Append(field.Name).Append(':').Append((int)field.Kind).Append(';');
                }
            }

            builder.Append('\n');
            if (asset.Nodes != null)
            {
                for (int i = 0; i < asset.Nodes.Count; i++)
                {
                    FsmGraphNodeData node = asset.Nodes[i];
                    if (node == null)
                        continue;

                    builder.Append(node.Id).Append('|')
                        .Append(node.ClassName).Append('|')
                        .Append(node.IsComposite ? '1' : '0').Append('|')
                        .Append(node.DefaultChildNodeId).Append('|');
                    if (node.ChildNodeIds != null)
                        builder.Append(string.Join(",", node.ChildNodeIds));
                    builder.Append('\n');
                }
            }

            if (asset.Edges != null)
            {
                for (int i = 0; i < asset.Edges.Count; i++)
                {
                    FsmGraphEdgeData edge = asset.Edges[i];
                    if (edge == null)
                        continue;

                    builder.Append(edge.FromNodeId).Append('>')
                        .Append(edge.ToNodeId).Append('@')
                        .Append(edge.ParentCompositeNodeId).Append(':')
                        .Append((int)edge.ConditionKind).Append('/')
                        .Append(edge.ConditionKey).Append('|')
                        .Append((int)edge.ConditionValueKind).Append('|')
                        .Append((int)edge.ConditionOp).Append('|')
                        .Append(edge.ConditionCompareValue).Append('\n');
                }
            }

            return builder.ToString();
        }

        public static bool IsGeneratedOutdated(FsmGraphAsset asset)
        {
            if (asset == null)
                return false;

            if (string.IsNullOrEmpty(asset.LastGeneratedSignature))
                return asset.Nodes != null && asset.Nodes.Count > 0;

            return !string.Equals(asset.LastGeneratedSignature, ComputeEditSignature(asset), StringComparison.Ordinal);
        }

        public static List<string> GetOwnerFieldNames(FsmGraphAsset asset)
        {
            var names = new List<string>();
            if (asset?.OwnerFields == null)
                return names;

            for (int i = 0; i < asset.OwnerFields.Count; i++)
            {
                FsmGraphOwnerFieldData field = asset.OwnerFields[i];
                if (field == null || string.IsNullOrEmpty(field.Name))
                    continue;

                names.Add(field.Name);
            }

            return names;
        }

        public static string GetEdgeLabel(FsmGraphEdgeData edge)
        {
            if (edge == null || edge.ConditionKind == FsmGraphConditionKind.None)
                return FsmGraphCondition.GetSourceLabel(FsmGraphConditionKind.None);

            string source = FsmGraphCondition.GetSourceLabel(edge.ConditionKind);
            if (string.IsNullOrEmpty(edge.ConditionKey))
                return source;

            string symbol = FsmGraphCondition.GetOpSymbol(edge.ConditionOp);
            if (string.IsNullOrEmpty(symbol))
                return $"{source} {edge.ConditionKey}";

            if (!FsmGraphCondition.NeedsCompareValue(edge.ConditionOp))
                return $"{source} {edge.ConditionKey} {symbol}";

            return $"{source} {edge.ConditionKey} {symbol} {edge.ConditionCompareValue}";
        }

        private static void RenameUserFiles(string userDir, FsmGraphAsset asset, Dictionary<string, string> classNames,
            string ownerClassName, bool includeOwner)
        {
            if (includeOwner)
                TryRenameUserFile(userDir, asset.GeneratedOwnerClassName, ownerClassName);

            foreach (KeyValuePair<string, string> pair in classNames)
            {
                if (!asset.TryGetNode(pair.Key, out FsmGraphNodeData node))
                    continue;

                TryRenameUserFile(userDir, node.GeneratedClassName, pair.Value);
            }
        }

        private static void SyncGeneratedUserNames(string userDir, FsmGraphAsset asset, Dictionary<string,
            string> classNames, string ownerClassName,
            bool includeOwner)
        {
            var expected = new List<string>();
            foreach (KeyValuePair<string, string> pair in classNames)
            {
                expected.Add(pair.Value);
                if (asset.TryGetNode(pair.Key, out FsmGraphNodeData node))
                    node.GeneratedClassName = pair.Value;
            }

            if (includeOwner && !string.IsNullOrEmpty(ownerClassName))
            {
                expected.Add(ownerClassName);
                asset.GeneratedOwnerClassName = ownerClassName;
            }

            List<string> previous = new List<string>(asset.GeneratedUserClassNames);
            for (int i = 0; i < previous.Count; i++)
            {
                string oldName = previous[i];
                if (string.IsNullOrEmpty(oldName) || expected.Contains(oldName))
                    continue;

                TryDeleteFileWithMeta($"{userDir}/{oldName}.User.cs");
            }

            asset.GeneratedUserClassNames = expected;
        }

        private static void TryRenameUserFile(string userDir, string oldName, string newName)
        {
            if (string.IsNullOrEmpty(oldName) || string.IsNullOrEmpty(newName) || oldName == newName)
                return;

            string oldPath = $"{userDir}/{oldName}.User.cs";
            string newPath = $"{userDir}/{newName}.User.cs";
            if (!File.Exists(oldPath))
                return;

            if (File.Exists(newPath))
            {
                TryDeleteFileWithMeta(oldPath);
                return;
            }

            File.Move(oldPath, newPath);
            TryMoveMeta(oldPath, newPath);
        }

        private static void CleanupOldGenFiles(string genDir, string keepFileName)
        {
            if (!Directory.Exists(genDir))
                return;

            string[] files = Directory.GetFiles(genDir, "*.cs");
            for (int i = 0; i < files.Length; i++)
            {
                string fileName = Path.GetFileName(files[i]);
                if (string.Equals(fileName, keepFileName, StringComparison.OrdinalIgnoreCase))
                    continue;

                TryDeleteFileWithMeta(files[i].Replace('\\', '/'));
            }
        }

        private static void TryDeleteFileWithMeta(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            if (File.Exists(assetPath))
                File.Delete(assetPath);

            string meta = assetPath + ".meta";
            if (File.Exists(meta))
                File.Delete(meta);
        }

        private static string BuildProvisionalTypeName(string ns, string className)
        {
            return $"{ns}.{className}, {DefaultAssemblyName}";
        }

        public static void SyncProvisionalBinding(FsmGraphAsset asset, FsmGraphNodeData node)
        {
            if (asset == null || node == null)
                return;

            if (string.IsNullOrWhiteSpace(node.ClassName))
                return;

            string className = SanitizeIdentifier(node.ClassName.Trim());
            if (!IsValidIdentifier(className))
                return;

            node.ClassName = className;
            string ns = ResolveNamespace(asset);
            node.StateTypeName = BuildProvisionalTypeName(ns, className);
        }

        public static string ResolveNamespace(FsmGraphAsset asset)
        {
            if (!string.IsNullOrWhiteSpace(asset.GeneratedNamespace))
                return asset.GeneratedNamespace.Trim();

            string safeName = SanitizeIdentifier(asset.name);
            return $"Game.Gameplay.Fsm.{safeName}";
        }

        public static string ResolveClassName(FsmGraphNodeData node)
        {
            if (node == null)
                return string.Empty;

            if (!string.IsNullOrWhiteSpace(node.ClassName))
                return SanitizeIdentifier(node.ClassName.Trim());

            if (!string.IsNullOrEmpty(node.StateTypeName))
            {
                Type type = Type.GetType(node.StateTypeName);
                if (type != null)
                    return SanitizeIdentifier(type.Name);
            }

            string id = node.Id ?? string.Empty;
            string shortId = id.Length <= 8 ? id : id.Substring(0, 8);
            string prefix = node.IsComposite ? "Composite" : "State";
            return SanitizeIdentifier($"{prefix}_{shortId}");
        }

        private static Dictionary<string, string> ResolveClassNames(FsmGraphAsset asset, List<string> errors)
        {
            var map = new Dictionary<string, string>();
            var used = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node == null)
                    continue;

                string className = ResolveClassName(node);
                if (!IsValidIdentifier(className))
                {
                    errors.Add($"节点 {node.Id} 类名非法：{className}");
                    continue;
                }

                if (!used.Add(className))
                {
                    errors.Add($"类名冲突：{className}");
                    continue;
                }

                node.ClassName = className;
                map[node.Id] = className;
            }

            return map;
        }

        public static string ResolveOwnerClassName(FsmGraphAsset asset)
        {
            if (asset == null)
                return string.Empty;

            if (!string.IsNullOrWhiteSpace(asset.OwnerClassName))
                return SanitizeIdentifier(asset.OwnerClassName.Trim());

            if (!string.IsNullOrEmpty(asset.OwnerTypeName))
            {
                Type type = Type.GetType(asset.OwnerTypeName);
                if (type != null)
                    return SanitizeIdentifier(type.Name);
            }

            return SanitizeIdentifier(asset.name) + "Owner";
        }

        public static void SyncOwnerProvisionalBinding(FsmGraphAsset asset)
        {
            if (asset == null)
                return;

            if (string.IsNullOrWhiteSpace(asset.OwnerClassName) && string.IsNullOrEmpty(asset.OwnerTypeName))
                return;

            string className = ResolveOwnerClassName(asset);
            if (!IsValidIdentifier(className))
                return;

            asset.OwnerClassName = className;

            Type existing = string.IsNullOrEmpty(asset.OwnerTypeName)
                ? null
                : Type.GetType(asset.OwnerTypeName);
            if (existing != null && existing.Name == className)
                return;

            asset.OwnerTypeName = BuildProvisionalTypeName(ResolveNamespace(asset), className);
        }

        private static void ValidateOwnerFields(FsmGraphAsset asset, List<string> errors)
        {
            if (asset.OwnerFields == null)
                return;

            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < asset.OwnerFields.Count; i++)
            {
                FsmGraphOwnerFieldData field = asset.OwnerFields[i];
                if (field == null || string.IsNullOrWhiteSpace(field.Name))
                {
                    errors.Add($"Owner 字段[{i}] 名称为空。");
                    continue;
                }

                string name = SanitizeIdentifier(field.Name.Trim());
                if (!IsValidIdentifier(name))
                {
                    errors.Add($"Owner 字段名非法：{field.Name}");
                    continue;
                }

                field.Name = name;
                if (!used.Add(name))
                    errors.Add($"Owner 字段名冲突：{name}");
            }
        }

        private static bool ShouldGenerateOwner(FsmGraphAsset asset, string ns, string ownerClassName)
        {
            if (string.IsNullOrEmpty(ownerClassName))
                return false;

            Type existing = string.IsNullOrEmpty(asset.OwnerTypeName)
                ? null
                : Type.GetType(asset.OwnerTypeName);
            if (existing == null)
                return true;

            return existing.Namespace == ns && existing.Name == ownerClassName;
        }

        private static bool TryResolveOwnerType(FsmGraphAsset asset, string ns, out Type ownerType, out string ownerTypeDisplay,
            out string ownerClassName, List<string> errors)
        {
            ownerType = null;
            ownerTypeDisplay = string.Empty;
            ownerClassName = ResolveOwnerClassName(asset);

            if (!IsValidIdentifier(ownerClassName))
            {
                errors.Add($"Owner 类名非法：{ownerClassName}");
                return false;
            }

            if (!string.IsNullOrEmpty(asset.OwnerTypeName))
                ownerType = Type.GetType(asset.OwnerTypeName);

            if (ownerType != null)
            {
                ownerTypeDisplay = GetOwnerTypeCodeName(ns, ownerClassName, ownerType);
                asset.OwnerClassName = ownerClassName;
                return true;
            }

            ownerTypeDisplay = ownerClassName;
            asset.OwnerClassName = ownerClassName;
            asset.OwnerTypeName = BuildProvisionalTypeName(ns, ownerClassName);
            return true;
        }

        private static string GetOwnerTypeCodeName(string ns, string ownerClassName, Type existing)
        {
            if (existing == null)
                return ownerClassName;

            if (!string.IsNullOrEmpty(existing.Namespace) && existing.Namespace == ns)
                return existing.Name;

            return GetTypeDisplayName(existing);
        }

        private static void SyncExistingUserFile(string userPath, string ns, string ownerType)
        {
            if (!File.Exists(userPath) || string.IsNullOrEmpty(ownerType))
                return;

            string source = File.ReadAllText(userPath);
            string patched = SyncUserFileOwnerType(source, ns, ownerType);
            if (patched == source)
                return;

            File.WriteAllText(userPath, patched, Encoding.UTF8);
        }

        private static string SyncUserFileOwnerType(string source, string ns, string ownerType)
        {
            if (string.IsNullOrEmpty(source))
                return source;

            string result = Regex.Replace(source, @"namespace\s+[\w.]+", $"namespace {ns}");
            result = Regex.Replace(result, @"FsmState<[^>\r\n]+>", $"FsmState<{ownerType}>");
            result = Regex.Replace(result, @"CompositeFsmState<[^>\r\n]+>", $"CompositeFsmState<{ownerType}>");
            result = Regex.Replace(result, @"IFsm<[^>\r\n]+>", $"IFsm<{ownerType}>");
            return result;
        }

        private static void BindGeneratedTypes(FsmGraphAsset asset, string ns, Dictionary<string, string> classNames)
        {
            foreach (KeyValuePair<string, string> pair in classNames)
            {
                if (!asset.TryGetNode(pair.Key, out FsmGraphNodeData node))
                    continue;

                string fullName = $"{ns}.{pair.Value}";
                node.StateTypeName = $"{fullName}, {DefaultAssemblyName}";
            }

            asset.Nodes = new List<FsmGraphNodeData>(asset.Nodes);
        }

        private static string GetTypeDisplayName(Type type)
        {
            if (type == null)
                return "object";

            if (!type.IsGenericType)
                return type.FullName?.Replace('+', '.') ?? type.Name;

            string name = type.FullName;
            int tick = name.IndexOf('`');
            if (tick >= 0)
                name = name.Substring(0, tick);

            name = name.Replace('+', '.');
            Type[] args = type.GetGenericArguments();
            var argNames = args.Select(GetTypeDisplayName);
            return $"{name}<{string.Join(", ", argNames)}>";
        }

        public static string SanitizeIdentifier(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "GeneratedState";

            var sb = new StringBuilder();
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsLetterOrDigit(c) || c == '_')
                    sb.Append(c);
                else if (c == ' ' || c == '-' || c == '.')
                    sb.Append('_');
            }

            string result = sb.ToString();
            if (result.Length == 0)
                return "GeneratedState";

            if (char.IsDigit(result[0]))
                result = "_" + result;

            return result;
        }

        public static bool IsValidIdentifier(string name)
        {
            return !string.IsNullOrEmpty(name) && Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$");
        }

        public static bool IsValidNamespace(string ns)
        {
            if (string.IsNullOrWhiteSpace(ns))
                return false;

            string[] parts = ns.Split('.');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!IsValidIdentifier(parts[i]))
                    return false;
            }

            return true;
        }

        public static string BuildConditionExpression(string ownerTypeDisplay, FsmGraphEdgeData edge)
        {
            string kindName = $"FsmGraphConditionKind.{edge.ConditionKind}";
            string keyLiteral = ToCSharpStringLiteral(edge.ConditionKey ?? string.Empty);
            string valueKindName = $"FsmGraphOwnerFieldKind.{edge.ConditionValueKind}";
            string opName = $"FsmGraphConditionOp.{edge.ConditionOp}";
            string compareLiteral = ToCSharpStringLiteral(edge.ConditionCompareValue ?? string.Empty);
            return
                $"FsmGraphCondition.Build<{ownerTypeDisplay}>({kindName}, {keyLiteral}, {valueKindName}, {opName}, {compareLiteral})";
        }

        private static string ToCSharpStringLiteral(string value)
        {
            if (value == null)
                value = string.Empty;

            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        public static HashSet<string> GetRootLevelNodeIds(FsmGraphAsset asset)
        {
            var childIds = new HashSet<string>();
            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node?.ChildNodeIds == null)
                    continue;

                for (int c = 0; c < node.ChildNodeIds.Length; c++)
                    childIds.Add(node.ChildNodeIds[c]);
            }

            var rootIds = new HashSet<string>();
            for (int i = 0; i < asset.Nodes.Count; i++)
            {
                FsmGraphNodeData node = asset.Nodes[i];
                if (node == null || childIds.Contains(node.Id))
                    continue;

                rootIds.Add(node.Id);
            }

            return rootIds;
        }
    }
}
