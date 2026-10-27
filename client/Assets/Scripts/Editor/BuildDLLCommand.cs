using HybridCLR.Editor;
using HybridCLR.Editor.Commands;
using System.IO;
using UnityEditor;
using UnityEngine;
using Game.Logger;

public static class BuildDLLCommand
{
    private const string EnableHybridClrScriptingDefineSymbol = "ENABLE_HYBRIDCLR";
    private const string AssemblyTextAssetPath = "GameRes/DLL";
    static BuildDLLCommand()
    {
#if ENABLE_HYBRIDCLR
        HybridCLR.Editor.SettingsUtil.Enable = true;
#else
        HybridCLR.Editor.SettingsUtil.Enable = false;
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
        CopyAOTAssemliesToAssetPath();
        CopyAOTAssembliesToAssetPath();
        AssetDatabase.Refresh();
    }

    public static void CopyAOTAssemliesToAssetPath()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        string aotAssembliesSrcDir = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
        string aotAssembliesDstDir = Path.Combine(Application.dataPath, AssemblyTextAssetPath);

        foreach (var dll in PatchSettingsUtils.PatchHybridConfig.AOTMetaAssemblies)
        {
            string srcDllPath = $"{aotAssembliesSrcDir}/{dll}";
            if (!File.Exists(srcDllPath))
            {
                GameLogger.LogError($"ab中添加AOT补充元数据dll:{srcDllPath} 时发生错误,文件不存在。裁剪后的AOT dll在BuildPlayer时才能生成，因此需要你先构建一次游戏App后再打包。");
                return;
            }
            string dllBytesPath = $"{aotAssembliesDstDir}/{dll}.bytes";
            File.Copy(srcDllPath, dllBytesPath, true);
            Debug.Log($"[CopyAOTAssembliesToAssetPath] copy AOT dll {srcDllPath} -> {dllBytesPath}");
        }
    }

    public static void CopyAOTAssembliesToAssetPath()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        string hotfixDllSrcDir = SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target);
        string hotfixAssembliesDstDir = Path.Combine(Application.dataPath, AssemblyTextAssetPath);
        foreach (var dll in SettingsUtil.HotUpdateAssemblyFilesExcludePreserved)
        {
            string dllPath = $"{hotfixDllSrcDir}/{dll}";
            string dllBytesPath = $"{hotfixAssembliesDstDir}/{dll}.bytes";
            File.Copy(dllPath, dllBytesPath, true);
            Debug.Log($"[CopyHotUpdateAssembliesToAssetPath] copy hotfix dll {dllPath} -> {dllBytesPath}");
        }
    }
}
