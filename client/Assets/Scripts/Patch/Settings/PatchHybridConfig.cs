using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PatchHybridConfig.
/// </summary>
[Serializable]
public class PatchHybridConfig
{
    public bool EnableHyBridCLR
    {
        get
        {
#if ENABLE_HYBRIDCLR
            return true;
#else
            return false;
#endif
        }
    }
    [Header("Auto sync with [HybridCLRGlobalSettings]")]
    public List<string> HotUpdateAssemblies = new List<string>()
    {
        "Assembly-CSharp.dll",
    };

    [Header("Need manual setting!")] 
    public List<string> AOTMetaAssemblies = new List<string>()
    {
        "mscorlib.dll",
        "System.dll",
        "System.Core.dll",
        "UnityEngine.CoreModule.dll",
    };

    /// <summary>
    /// Dll of main business logic assembly
    /// </summary>
    public string LogicMainDllName = "Assembly-CSharp.dll";

    /// <summary>
    /// 程序集文本资产打包Asset后缀名
    /// </summary>
    public string AssemblyTextAssetExtension = ".bytes";

    /// <summary>
    /// 程序集文本资产资源目录
    /// </summary>
    public string AssemblyTextAssetPath = "AssetRaw/DLL";

    /// <summary>
    /// Resources HybridCLRGlobalSettings Dir
    /// </summary>
    public string HybridCLRGlobalSettings = "Settings/HybridCLRGlobalSettings";
}
