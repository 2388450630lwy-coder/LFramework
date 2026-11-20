using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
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
            return File.Exists(FantasyServerPaths.StartScriptFile);
        }

        public static bool CanStopGateServer()
        {
            return File.Exists(FantasyServerPaths.StopScriptFile);
        }

        public static bool CanExportNetworkProtocol()
        {
            return File.Exists(FantasyServerPaths.ExportProtocolScriptFile);
        }

        public static bool StartGateServer()
        {
            string scriptPath = FantasyServerPaths.StartScriptFile;
            if (!File.Exists(scriptPath))
            {
                EditorUtility.DisplayDialog("启动服务器", $"未找到启动脚本：\n{scriptPath}", "确定");
                return false;
            }

            string serverRoot = FantasyServerPaths.ServerRoot;
            if (!Directory.Exists(serverRoot))
            {
                EditorUtility.DisplayDialog("启动服务器", $"未找到 Server 目录：\n{serverRoot}", "确定");
                return false;
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = scriptPath,
                WorkingDirectory = serverRoot,
                UseShellExecute = true,
            };

            if (Application.platform == RuntimePlatform.OSXEditor)
            {
                startInfo.FileName = "/usr/bin/open";
                startInfo.Arguments = $"-a Terminal \"{scriptPath}\"";
                startInfo.UseShellExecute = false;
            }

            using Process process = Process.Start(startInfo);
            if (process == null)
                return false;
            GameLogger.Log($"已启动 Gate 服务器脚本: {scriptPath}", Channel.NetWork);
            return true;
        }

        public static async Task<bool> StopGateServerAsync()
        {
            string scriptPath = FantasyServerPaths.StopScriptFile;
            if (!File.Exists(scriptPath))
            {
                EditorUtility.DisplayDialog("停止服务器", $"未找到脚本：\n{scriptPath}", "确定");
                return false;
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = Application.platform == RuntimePlatform.WindowsEditor ? "cmd.exe" : "/bin/bash",
                Arguments = Application.platform == RuntimePlatform.WindowsEditor
                    ? $"/c \"{scriptPath}\"" : $"\"{scriptPath}\"",
                WorkingDirectory = FantasyServerPaths.ServerRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            using Process process = Process.Start(startInfo);
            if (process == null)
                return false;
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            await Task.Run(() => process.WaitForExit());
            string output = await outputTask;
            string error = await errorTask;
            if (process.ExitCode != 0)
            {
                Debug.LogError($"停止 Gate 服务器失败 (exit {process.ExitCode})\n{output}\n{error}");
                return false;
            }
            GameLogger.Log($"{output}\n{error}", Channel.NetWork);
            return true;
        }

        public static async Task<FantasyServerExportResult> ExportNetworkProtocolAsync(bool showSuccessDialog)
        {
            string scriptPath = FantasyServerPaths.ExportProtocolScriptFile;
            string toolsRoot = FantasyServerPaths.ToolsRoot;

            if (!File.Exists(scriptPath))
            {
                EditorUtility.DisplayDialog("导出网络协议", $"未找到脚本：\n{scriptPath}", "确定");
                return new FantasyServerExportResult(false, string.Empty, -1);
            }

            if (!Directory.Exists(toolsRoot))
            {
                EditorUtility.DisplayDialog("导出网络协议", $"未找到 Tools 目录：\n{toolsRoot}", "确定");
                return new FantasyServerExportResult(false, string.Empty, -1);
            }

            FantasyServerExportResult result = await RunExportProtocolAsync(scriptPath, toolsRoot);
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

        private static async Task<FantasyServerExportResult> RunExportProtocolAsync(string scriptPath, string toolsRoot)
        {
            var outputBuilder = new StringBuilder();
            bool isWindows = Application.platform == RuntimePlatform.WindowsEditor;
            var startInfo = new ProcessStartInfo
            {
                FileName = isWindows ? "cmd.exe" : "/bin/bash",
                Arguments = isWindows ? $"/c \"{scriptPath}\"" : $"\"{scriptPath}\"",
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
                EditorUtility.DisplayDialog("导出网络协议", "无法启动协议导出脚本。", "确定");
                return new FantasyServerExportResult(false, string.Empty, -1);
            }

            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            await Task.Run(() => process.WaitForExit());
            string stdout = await outputTask;
            string stderr = await errorTask;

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
