using System.Diagnostics;
using UnityEditor;
using UnityEngine;
using Game.Logger;

/// <summary>
/// 打开文件夹相关的实用函数。
/// </summary>
public static class OpenFolder
{
    /// <summary>
    /// 打开 Data Path 文件夹。
    /// </summary>
    [MenuItem("游戏框架/打开目录/ApplicationData Path", false, 10)]
    public static void OpenFolderDataPath()
    {
        Execute(Application.dataPath);
    }

    /// <summary>
    /// 打开 Persistent Data Path 文件夹。
    /// </summary>
    [MenuItem("游戏框架/打开目录/Persistent Data Path", false, 11)]
    public static void OpenFolderPersistentDataPath()
    {
        Execute(Application.persistentDataPath);
    }

    /// <summary>
    /// 打开 Streaming Assets Path 文件夹。
    /// </summary>
    [MenuItem("游戏框架/打开目录/Streaming Assets Path", false, 12)]
    public static void OpenFolderStreamingAssetsPath()
    {
        Execute(Application.streamingAssetsPath);
    }

    /// <summary>
    /// 打开 Temporary Cache Path 文件夹。
    /// </summary>
    [MenuItem("游戏框架/打开目录/Temporary Cache Path", false, 13)]
    public static void OpenFolderTemporaryCachePath()
    {
        Execute(Application.temporaryCachePath);
    }

    [MenuItem("游戏框架/打开目录/Config Path")]
    public static void OpenConfigFolder()
    {
        Execute(Application.dataPath + @"/../../Design/Configs/GameConfig");
    }

#if UNITY_2018_3_OR_NEWER

    /// <summary>
    /// 打开 Console Log Path 文件夹。
    /// </summary>
    [MenuItem("游戏框架/打开目录/Console Log Path", false, 14)]
    public static void OpenFolderConsoleLogPath()
    {
        Execute(System.IO.Path.GetDirectoryName(Application.consoleLogPath));
    }

#endif

    /// <summary>
    /// 打开指定路径的文件夹。
    /// </summary>
    /// <param name="folder">要打开的文件夹的路径。</param>
    public static void Execute(string folder)
    {
        folder = $"\"{folder}\"";
        switch (Application.platform)
        {
            case RuntimePlatform.WindowsEditor:
                Process.Start("Explorer.exe", folder.Replace('/', '\\'));
                break;

            case RuntimePlatform.OSXEditor:
                Process.Start("open", folder);
                break;
            default:
                GameLogger.LogError($"当前平台不支持打开文件夹：'{Application.platform}'。");
            break;
        }
    }
}
