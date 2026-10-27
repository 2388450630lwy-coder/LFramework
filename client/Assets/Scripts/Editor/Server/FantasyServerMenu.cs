using System.Diagnostics;
using System.IO;
using Game.Logger;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Server
{
    public static class FantasyServerMenu
    {
        [MenuItem(FantasyServerPaths.MenuRoot + "/一键启动 Gate 服务器", false, 100)]
        public static void StartGateServer()
        {
            string batchPath = FantasyServerPaths.StartBatchFile;
            if (!File.Exists(batchPath))
            {
                EditorUtility.DisplayDialog("启动服务器", $"未找到启动脚本：\n{batchPath}", "确定");
                return;
            }

            string serverRoot = FantasyServerPaths.ServerRoot;
            if (!Directory.Exists(serverRoot))
            {
                EditorUtility.DisplayDialog("启动服务器", $"未找到 Server 目录：\n{serverRoot}", "确定");
                return;
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = batchPath,
                WorkingDirectory = serverRoot,
                UseShellExecute = true,
            };

            Process.Start(startInfo);
            GameLogger.Log($"已启动 Gate 服务器脚本: {batchPath}", Game.Logger.Channel.NetWork);
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/一键启动 Gate 服务器", true)]
        public static bool ValidateStartGateServer()
        {
            return File.Exists(FantasyServerPaths.StartBatchFile);
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/停止 Gate 服务器", false, 105)]
        public static void StopGateServer()
        {
            string batchPath = FantasyServerPaths.StopBatchFile;
            if (!File.Exists(batchPath))
            {
                EditorUtility.DisplayDialog("停止服务器", $"未找到脚本：\n{batchPath}", "确定");
                return;
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = batchPath,
                WorkingDirectory = FantasyServerPaths.ServerRoot,
                UseShellExecute = true,
            };

            Process.Start(startInfo);
            GameLogger.Log($"已执行停止 Gate 服务器脚本: {batchPath}", Game.Logger.Channel.NetWork);
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/停止 Gate 服务器", true)]
        public static bool ValidateStopGateServer()
        {
            return File.Exists(FantasyServerPaths.StopBatchFile);
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/打开 Server 目录", false, 200)]
        public static void OpenServerFolder()
        {
            string serverRoot = FantasyServerPaths.ServerRoot;
            if (!Directory.Exists(serverRoot))
            {
                EditorUtility.DisplayDialog("打开目录", $"未找到 Server 目录：\n{serverRoot}", "确定");
                return;
            }

            EditorUtility.RevealInFinder(serverRoot);
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/打开 StartServer.bat", false, 201)]
        public static void RevealStartBatchFile()
        {
            string batchPath = FantasyServerPaths.StartBatchFile;
            if (!File.Exists(batchPath))
            {
                EditorUtility.DisplayDialog("打开脚本", $"未找到：\n{batchPath}", "确定");
                return;
            }

            EditorUtility.RevealInFinder(batchPath);
        }
    }
}
