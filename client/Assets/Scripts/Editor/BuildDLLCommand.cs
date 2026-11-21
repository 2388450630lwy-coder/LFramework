using System;
using System.Collections.Generic;
using System.IO;
using Game.Logger;
using HybridCLR.Editor;
using HybridCLR.Editor.Commands;
using UnityEditor;
using UnityEngine;

public static class BuildDLLCommand
{
    private const string AssemblyTextAssetPath = "GameRes/DLL";

    static BuildDLLCommand()
    {
#if ENABLE_HYBRIDCLR
        SettingsUtil.Enable = true;
#else
        SettingsUtil.Enable = false;
#endif
    }

    [MenuItem("HybridCLR/Build/BuildAssets And Copy ToAssemblyTextAssetPath")]
    public static void BuildAndCopyDlls()
    {
        BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
        CompileDllCommand.CompileDll(target);
        CopyAOTHotUpdateDlls();
    }

    public static void CopyAOTHotUpdateDlls()
    {
        SyncHotUpdateAssembliesConfig();
        CleanObsoleteDllBytes();
        CopyAOTAssembliesToAssetPath();
        CopyHotUpdateAssembliesToAssetPath();
        AssetDatabase.Refresh();
    }

    public static void CopyAOTAssembliesToAssetPath()
    {
        BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
        string aotAssembliesSrcDir = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
        string aotAssembliesDstDir = GetOutputDirectory();

        foreach (var dll in PatchSettingsUtils.PatchHybridConfig.AOTMetaAssemblies)
        {
            string srcDllPath = $"{aotAssembliesSrcDir}/{dll}";
            if (!File.Exists(srcDllPath))
            {
                GameLogger.LogError($"ab中添加AOT补充元数据dll:{srcDllPath} 时发生错误,文件不存在。裁剪后的AOT dll在BuildPlayer时才能生成，因此需要你先构建一次游戏App后再打包。");
                continue;
            }

            string dllBytesPath = $"{aotAssembliesDstDir}/{dll}.bytes";
            File.Copy(srcDllPath, dllBytesPath, true);
            Debug.Log($"[CopyAOTAssembliesToAssetPath] copy AOT dll {srcDllPath} -> {dllBytesPath}");
        }
    }

    public static void CopyHotUpdateAssembliesToAssetPath()
    {
        BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
        string hotfixDllSrcDir = SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target);
        string hotfixAssembliesDstDir = GetOutputDirectory();

        foreach (var dll in PatchSettingsUtils.PatchHybridConfig.HotUpdateAssemblies)
        {
            string dllPath = $"{hotfixDllSrcDir}/{dll}";
            if (!File.Exists(dllPath))
            {
                GameLogger.LogError($"[CopyHotUpdateAssembliesToAssetPath] 热更dll不存在: {dllPath}");
                continue;
            }

            string dllBytesPath = $"{hotfixAssembliesDstDir}/{dll}.bytes";
            File.Copy(dllPath, dllBytesPath, true);
            Debug.Log($"[CopyHotUpdateAssembliesToAssetPath] copy hotfix dll {dllPath} -> {dllBytesPath}");
        }
    }

    private static string GetOutputDirectory()
    {
        string outputDir = Path.Combine(Application.dataPath, AssemblyTextAssetPath);
        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        return outputDir;
    }

    private static void SyncHotUpdateAssembliesConfig()
    {
        PatchSettings settings = PatchSettingsUtils.PatchSettings;
        if (settings == null || settings.PatchHybridConfig == null)
            return;

        List<string> configuredHotUpdateDlls = SettingsUtil.HotUpdateAssemblyFilesExcludePreserved;
        if (configuredHotUpdateDlls == null || configuredHotUpdateDlls.Count == 0)
            return;

        List<string> targetList = settings.PatchHybridConfig.HotUpdateAssemblies;
        bool isSame = targetList != null && targetList.Count == configuredHotUpdateDlls.Count;
        if (isSame)
        {
            for (int i = 0; i < targetList.Count; i++)
            {
                if (!string.Equals(targetList[i], configuredHotUpdateDlls[i], StringComparison.Ordinal))
                {
                    isSame = false;
                    break;
                }
            }
        }

        if (isSame)
            return;

        settings.PatchHybridConfig.HotUpdateAssemblies = new List<string>(configuredHotUpdateDlls);
        EditorUtility.SetDirty(settings);
    }

    private static void CleanObsoleteDllBytes()
    {
        string outputDir = GetOutputDirectory();
        var expectedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string dll in PatchSettingsUtils.PatchHybridConfig.AOTMetaAssemblies)
            expectedFileNames.Add($"{dll}.bytes");

        foreach (string dll in PatchSettingsUtils.PatchHybridConfig.HotUpdateAssemblies)
            expectedFileNames.Add($"{dll}.bytes");

        foreach (string filePath in Directory.GetFiles(outputDir, "*.bytes", SearchOption.TopDirectoryOnly))
        {
            string fileName = Path.GetFileName(filePath);
            if (expectedFileNames.Contains(fileName))
                continue;

            File.Delete(filePath);
            string metaPath = $"{filePath}.meta";
            if (File.Exists(metaPath))
                File.Delete(metaPath);
        }
    }
}
