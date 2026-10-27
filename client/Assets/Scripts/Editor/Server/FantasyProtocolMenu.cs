using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Server
{
    public static class FantasyProtocolMenu
    {
        [MenuItem(FantasyServerPaths.MenuRoot + "/一键导出网络协议", false, 110)]
        public static void ExportNetworkProtocol()
        {
            string batchPath = FantasyServerPaths.ExportProtocolBatchFile;
            string toolsRoot = FantasyServerPaths.ToolsRoot;

            if (!File.Exists(batchPath))
            {
                EditorUtility.DisplayDialog("导出网络协议", $"未找到脚本：\n{batchPath}", "确定");
                return;
            }

            if (!Directory.Exists(toolsRoot))
            {
                EditorUtility.DisplayDialog("导出网络协议", $"未找到 Tools 目录：\n{toolsRoot}", "确定");
                return;
            }

            var outputBuilder = new StringBuilder();
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"{batchPath}\"",
                WorkingDirectory = toolsRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            using Process process = Process.Start(startInfo);
            if (process == null)
            {
                EditorUtility.DisplayDialog("导出网络协议", "无法启动 export-protocol.bat。", "确定");
                return;
            }

            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (!string.IsNullOrWhiteSpace(stdout))
                outputBuilder.AppendLine(stdout.TrimEnd());
            if (!string.IsNullOrWhiteSpace(stderr))
                outputBuilder.AppendLine(stderr.TrimEnd());

            string logText = outputBuilder.ToString();
            if (process.ExitCode == 0)
            {
                if (!string.IsNullOrEmpty(logText))
                    UnityEngine.Debug.Log($"[export-protocol]\n{logText}");
                else
                    UnityEngine.Debug.Log("[export-protocol] Protocol export completed.");

                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("导出网络协议", "协议导出成功，已刷新 Unity 资源。", "确定");
            }
            else
            {
                UnityEngine.Debug.LogError($"[export-protocol] 失败 (exit {process.ExitCode})\n{logText}");
                EditorUtility.DisplayDialog("导出网络协议", $"导出失败，退出码 {process.ExitCode}。\n详见 Console。", "确定");
            }
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/一键导出网络协议", true)]
        public static bool ValidateExportNetworkProtocol()
        {
            return File.Exists(FantasyServerPaths.ExportProtocolBatchFile);
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/打开 NetworkProtocol 目录", false, 202)]
        public static void OpenNetworkProtocolFolder()
        {
            string protoDir = Path.Combine(FantasyServerPaths.ToolsRoot, "NetworkProtocol");
            if (!Directory.Exists(protoDir))
            {
                EditorUtility.DisplayDialog("打开目录", $"未找到：\n{protoDir}", "确定");
                return;
            }

            EditorUtility.RevealInFinder(protoDir);
        }

        [MenuItem(FantasyServerPaths.MenuRoot + "/打开 export-protocol.bat", false, 203)]
        public static void RevealExportProtocolBatch()
        {
            string batchPath = FantasyServerPaths.ExportProtocolBatchFile;
            if (!File.Exists(batchPath))
            {
                EditorUtility.DisplayDialog("打开脚本", $"未找到：\n{batchPath}", "确定");
                return;
            }

            EditorUtility.RevealInFinder(batchPath);
        }
    }
}
