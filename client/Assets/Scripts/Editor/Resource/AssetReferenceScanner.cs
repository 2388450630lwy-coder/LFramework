using System;
using System.Collections.Generic;
using UnityEditor;

namespace Game.Editor
{
    internal static class AssetReferenceScanner
    {
        private const string AssetsRoot = "Assets/";

        public static List<string> CollectDependencies(IReadOnlyList<string> targetPaths, bool recursive)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < targetPaths.Count; i++)
            {
                string targetPath = targetPaths[i];
                if (string.IsNullOrEmpty(targetPath) || !targetPath.StartsWith(AssetsRoot, StringComparison.Ordinal))
                    continue;

                string[] dependencies = AssetDatabase.GetDependencies(targetPath, recursive);
                for (int d = 0; d < dependencies.Length; d++)
                {
                    string dependency = dependencies[d];
                    if (dependency == targetPath || !dependency.StartsWith(AssetsRoot, StringComparison.Ordinal))
                        continue;

                    result.Add(dependency);
                }
            }

            return SortPaths(result);
        }

        public static List<string> FindReferencers(IReadOnlyList<string> targetPaths, Action<float, string> reportProgress)
        {
            var targets = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < targetPaths.Count; i++)
            {
                string path = targetPaths[i];
                if (!string.IsNullOrEmpty(path) && path.StartsWith(AssetsRoot, StringComparison.Ordinal))
                    targets.Add(path);
            }

            if (targets.Count == 0)
                return new List<string>();

            string[] allPaths = AssetDatabase.GetAllAssetPaths();
            var referencers = new HashSet<string>(StringComparer.Ordinal);
            int candidateCount = 0;
            for (int i = 0; i < allPaths.Length; i++)
            {
                string candidate = allPaths[i];
                if (!candidate.StartsWith(AssetsRoot, StringComparison.Ordinal) || targets.Contains(candidate))
                    continue;

                candidateCount++;
            }

            int processed = 0;
            for (int i = 0; i < allPaths.Length; i++)
            {
                string candidate = allPaths[i];
                if (!candidate.StartsWith(AssetsRoot, StringComparison.Ordinal) || targets.Contains(candidate))
                    continue;

                processed++;
                if (reportProgress != null && candidateCount > 0 && processed % 64 == 0)
                    reportProgress(processed / (float)candidateCount, candidate);

                string[] dependencies = AssetDatabase.GetDependencies(candidate, false);
                for (int d = 0; d < dependencies.Length; d++)
                {
                    if (!targets.Contains(dependencies[d]))
                        continue;

                    referencers.Add(candidate);
                    break;
                }
            }

            reportProgress?.Invoke(1f, string.Empty);
            return SortPaths(referencers);
        }

        private static List<string> SortPaths(HashSet<string> paths)
        {
            var list = new List<string>(paths);
            list.Sort(StringComparer.Ordinal);
            return list;
        }
    }
}