using System.Diagnostics;
using System.IO;
using System.Text;
using Game.Logger;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.Editor.Server
{
    public static class FantasyServerOperations
    {
        public static bool CanStartGateServer()
        {
            return File.Exists(FantasyServerPaths.StartBatchFile);
        }

        public static bool CanStopGateServer()
        {
            return File.Exists(FantasyServerPaths.StopBatchFile);
        }

        public static bool CanExportNetworkProtocol()
        {
            return File.Exists(FantasyServerPaths.ExportProtocolBatchFile);
        }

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
            GameLogger.Log($"已启动 Gate 服务器脚本: {batchPath}", Channel.NetWork);
        }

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
            GameLogger.Log($"已执行停止 Gate 服务器脚本: {batchPath}", Channel.NetWork);
        }

        public static FantasyServerExportResult ExportNetworkProtocol(bool showSuccessDialog)
        {
            string batchPath = FantasyServerPaths.ExportProtocolBatchFile;
            string toolsRoot = FantasyServerPaths.ToolsRoot;

            if (!File.Exists(batchPath))
            {
                EditorUtility.DisplayDialog("导出网络协议", $"未找到脚本：\n{batchPath}", "确定");
                return new FantasyServerExportResult(false, string.Empty, -1);
            }

            if (!Directory.Exists(toolsRoot))
            {
                EditorUtility.DisplayDialog("导出网络协议", $"未找到 Tools 目录：\n{toolsRoot}", "确定");
                return new FantasyServerExportResult(false, string.Empty, -1);
            }

            FantasyServerExportResult result = RunExportProtocolBatch(batchPath, toolsRoot);
            if (result.ExitCode < 0)
                return result;

            if (result.Success)
            {
                LogExportSuccess(result.LogText);
                AssetDatabase.Refresh();
                if (showSuccessDialog)
                    EditorUtility.DisplayDialog("导出网络协议", "协议导出成功，已刷新 Unity 资源。", "确定");
                return result;
            }

            Debug.LogError($"[export-protocol] 失败 (exit {result.ExitCode})\n{result.LogText}");
            EditorUtility.DisplayDialog("导出网络协议", $"导出失败，退出码 {result.ExitCode}。\n详见 Console。", "确定");
            return result;
        }

        private static FantasyServerExportResult RunExportProtocolBatch(string batchPath, string toolsRoot)
        {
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
                return new FantasyServerExportResult(false, string.Empty, -1);
            }

            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (!string.IsNullOrWhiteSpace(stdout))
                outputBuilder.AppendLine(stdout.TrimEnd());
            if (!string.IsNullOrWhiteSpace(stderr))
                outputBuilder.AppendLine(stderr.TrimEnd());

            string logText = outputBuilder.ToString();
            bool success = process.ExitCode == 0;
            return new FantasyServerExportResult(success, logText, process.ExitCode);
        }

        private static void LogExportSuccess(string logText)
        {
            if (!string.IsNullOrEmpty(logText))
                Debug.Log($"[export-protocol]\n{logText}");
            else
                Debug.Log("[export-protocol] Protocol export completed.");
        }
    }
}
