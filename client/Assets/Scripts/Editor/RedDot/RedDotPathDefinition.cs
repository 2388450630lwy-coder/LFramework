using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Microsoft.CSharp;
using UnityEngine;

namespace Game.Core
{
    [Serializable]
    public struct RedDotPathEntry
    {
        [Tooltip("路径字符串，用 / 分隔层级")]
        public string Path;

        [Tooltip("自动生成的 hash 值（FNV-1a 64-bit）")]
        public long Hash;

        [Tooltip("路径说明")]
        public string Comment;

        public RedDotPathEntry(string path, long hash, string comment = "")
        {
            Path = path;
            Hash = hash;
            Comment = comment;
        }
    }

    [CreateAssetMenu(fileName = "RedDotPathDefinition", menuName = "Game/RedDot Path Definition")]
    public class RedDotPathDefinition : ScriptableObject
    {
        [Tooltip("所有红点路径定义")]
        public List<RedDotPathEntry> Paths = new List<RedDotPathEntry>();

        [Tooltip("生成的常量类名")]
        public string ClassName = "RedDotPaths";

        [Tooltip("生成的常量命名空间")]
        public string Namespace = "Game.Core";

        [Tooltip("输出路径（相对于 Assets/）")]
        public string OutputPath = "Scripts/HotPatch/Core/RedDot/Generated/RedDotPaths.cs";

        [Tooltip("注册代码输出路径（相对于 Assets/）")]
        public string RegistrationOutputPath = "Scripts/HotPatch/Core/RedDot/Generated/RedDotPathRegistration.cs";

        /// <summary>
        /// 运行时和生成代码统一使用 _ 作为层级分隔符。
        /// </summary>
        public static string NormalizePath(string path)
        {
            return string.IsNullOrWhiteSpace(path)
                ? string.Empty : path.Trim().Replace('/', '_');
        }

        internal static string GetConstantName(string path)
        {
            return NormalizePath(path).Replace('-', '_').Replace(' ', '_');
        }

        public void RecalculateHashes()
        {
            // List<T> 的索引赋值会改变版本号，foreach 会因此抛出 InvalidOperationException。
            for (int i = 0; i < Paths.Count; i++)
            {
                RedDotPathEntry entry = Paths[i];
                string normalizedPath = NormalizePath(entry.Path);
                long hash = RedDotHash.Compute(normalizedPath);
                Paths[i] = new RedDotPathEntry(normalizedPath, hash, entry.Comment);
            }
        }

        public bool Validate(out List<string> errors)
        {
            errors = new List<string>();
            HashSet<long> hashSet = new HashSet<long>();
            HashSet<string> pathSet = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> constantNames = new HashSet<string>(StringComparer.Ordinal);
            using CSharpCodeProvider codeProvider = new CSharpCodeProvider();
            if (!codeProvider.IsValidIdentifier(ClassName))
                errors.Add($"生成类名无效：'{ClassName}'");

            if (!string.IsNullOrEmpty(Namespace))
            {
                foreach (string part in Namespace.Split('.'))
                {
                    if (!codeProvider.IsValidIdentifier(part))
                        errors.Add($"生成命名空间包含无效名称：'{part}'");
                }
            }

            for (int i = 0; i < Paths.Count; i++)
            {
                RedDotPathEntry entry = Paths[i];
                string normalizedPath = NormalizePath(entry.Path);
                if (string.IsNullOrWhiteSpace(normalizedPath))
                {
                    errors.Add($"Entry {i}: path is empty");
                    continue;
                }

                if (!pathSet.Add(normalizedPath))
                    errors.Add($"Entry {i}: duplicate path '{normalizedPath}'");

                string constantName = GetConstantName(normalizedPath);
                if (!codeProvider.IsValidIdentifier(constantName) || constantName == ClassName)
                    errors.Add($"第 {i + 1} 条路径的常量名无效：'{constantName}'");
                else if (!constantNames.Add(constantName))
                    errors.Add($"第 {i + 1} 条路径生成了重复常量名：'{constantName}'");

                long expectedHash = RedDotHash.Compute(normalizedPath);
                if (entry.Hash != expectedHash)
                {
                    errors.Add($"Entry {i}: stale hash for path '{normalizedPath}' "
                        + $"(stored=0x{entry.Hash:X16}, expected=0x{expectedHash:X16})");
                }

                if (expectedHash == 0L)
                {
                    errors.Add($"Entry {i}: hash for path '{normalizedPath}' is reserved zero");
                }

                if (!hashSet.Add(expectedHash))
                {
                    errors.Add($"Entry {i}: hash collision for path '{normalizedPath}' (hash=0x{expectedHash:X16})");
                }

                string[] segments = normalizedPath.Split('_');
                for (int j = 0; j < segments.Length; j++)
                {
                    if (string.IsNullOrEmpty(segments[j]))
                    {
                        errors.Add($"Entry {i}: empty segment at position {j} in path '{normalizedPath}'");
                    }
                }
            }

            for (int i = 0; i < Paths.Count; i++)
            {
                string normalizedPath = NormalizePath(Paths[i].Path);
                int lastSep = normalizedPath.LastIndexOf('_');
                if (lastSep <= 0) continue;

                string parentPath = normalizedPath.Substring(0, lastSep);
                if (!pathSet.Contains(parentPath))
                {
                    errors.Add($"Entry {i}: missing parent path '{parentPath}' for '{normalizedPath}'");
                }
            }

            return errors.Count == 0;
        }
    }
}
