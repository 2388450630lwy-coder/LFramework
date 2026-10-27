using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PatchSettingsUtils
{
    private static readonly string GlobalSettingsPath = $"PatchSettings/PatchSettings";
    public static readonly string StreamingAssetsPath = Application.streamingAssetsPath;
    private static PatchSettings _patchSettings;
    public static PatchSettings PatchSettings
    {
        get
        {
            if (_patchSettings == null)
                _patchSettings = GetSingletonAssetsByResources<PatchSettings>(GlobalSettingsPath);

            return _patchSettings;
        }
    }

    private static T GetSingletonAssetsByResources<T>(string assetsPath) where T : ScriptableObject, new()
    {
        string assetType = typeof(T).Name;
#if UNITY_EDITOR
        string[] globalAssetPaths = UnityEditor.AssetDatabase.FindAssets($"t:{assetType}");
        if (globalAssetPaths.Length > 1)
        {
            foreach (var assetPath in globalAssetPaths)
            {
                string repeatedPath = UnityEditor.AssetDatabase.GUIDToAssetPath(assetPath);
                Debug.LogError($"Could not had Multiple {assetType}. Repeated Path: {repeatedPath}");
            }

            throw new Exception($"Could not had Multiple {assetType}");
        }
#endif
        T customGlobalSettings = Resources.Load<T>(assetsPath);
        if (customGlobalSettings == null)
        {
            Debug.LogError($"Could not found {assetType} asset，so auto create:{assetsPath}.");
            return null;
        }
        return customGlobalSettings;
    }


    public static PatchHybridConfig PatchHybridConfig => PatchSettings.PatchHybridConfig;
    public static PatchResourcesConfig ResourcesAreaSettings => PatchSettings.PatchResourcesConfig;

    public static string GetResDownLoadPath(string packageName, string fileName = "")
    {
        return Path.Combine(CompleteDownLoadPath, packageName, GetPlatformName(), fileName).Replace("\\", "/");
    }

    public static List<string> GetResPackageNames()
    {
        return ResourcesAreaSettings.ResPackageNames;
    }

    public static PatchServerTypeEnum GetServerTypeEnum()
    {
        return ResourcesAreaSettings.ServerType;
    }

    public static string CompleteDownLoadPath
    {
        get
        {
            string url = "";
            if (ResourcesAreaSettings.ServerType == PatchServerTypeEnum.Extranet)
            {
                url = ResourcesAreaSettings.ExtraResourceSourceUrl;
            }
            else if (ResourcesAreaSettings.ServerType == PatchServerTypeEnum.Formal)
            {
                url = ResourcesAreaSettings.FormalResourceSourceUrl;
            }
            else if (ResourcesAreaSettings.ServerType == PatchServerTypeEnum.Intranet)
            {
                url = ResourcesAreaSettings.InnerResourceSourceUrl;
            }
            else
            {
                url = ResourcesAreaSettings.EditorResourceSourceUrl;
            }

            return url;
        }
    }

    /// <summary>
    /// 平台名字
    /// </summary>
    /// <returns></returns>
    public static string GetPlatformName()
    {
#if UNITY_ANDROID
        return "Android";
#elif UNITY_IOS
        return "IOS";
#else
        switch (Application.platform)
        {
            case RuntimePlatform.WindowsEditor:
                return "Windows64";
            case RuntimePlatform.WindowsPlayer:
                return "Windows64";

            case RuntimePlatform.OSXEditor:
            case RuntimePlatform.OSXPlayer:
                return "MacOS";

            case RuntimePlatform.IPhonePlayer:
                return "IOS";

            case RuntimePlatform.Android:
                return "Android";

            case RuntimePlatform.WebGLPlayer:
                return "WebGL";

            default:
                return Application.platform.ToString();
        }
#endif
    }
}
