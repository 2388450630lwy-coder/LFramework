using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace Game.Editor.Luban
{
    public sealed class LubanGenerateResult
    {
        public bool Success;
        public int ExitCode;
        public string Output;
        public string Error;
    }

    /// <summary>
    /// 异步调用 dotnet Luban.dll 打表。
    /// </summary>
    public static class LubanGenerateRunner
    {
        public static bool IsRunning { get; private set; }

        public static string BuildCommandPreview()
        {
            string validatorPath = System.IO.Path.Combine(LubanPathSettings.ConfigRoot, "tools", "ValidateBasicTables.cs");
            return "dotnet " + BuildExportArguments(false) + "\n"
                + "dotnet " + BuildExportArguments(true) + "\n"
                + $"dotnet run --file \"{validatorPath}\" -- \"{LubanPathSettings.OutputDataDir}\"\n"
                + "dotnet " + BuildErrorCodeArguments() + "\n"
                + "dotnet " + BuildDropdownArguments();
        }

        public static async Task<LubanGenerateResult> RunAsync(Action<string> onLog = null)
        {
            if (IsRunning)
            {
                return new LubanGenerateResult
                {
                    Success = false,
                    ExitCode = -1,
                    Error = "打表正在进行中，请稍候。"
                };
            }

            if (!System.IO.File.Exists(LubanPathSettings.LubanDllPath))
            {
                return new LubanGenerateResult
                {
                    Success = false,
                    ExitCode = -1,
                    Error = $"未找到 Luban.dll：{LubanPathSettings.LubanDllPath}\n请从 {LubanPathSettings.DownloadGuideUrl} 下载并解压到 Tables/Tools/Luban。"
                };
            }

            if (!System.IO.File.Exists(LubanPathSettings.ConfPath))
            {
                return new LubanGenerateResult
                {
                    Success = false,
                    ExitCode = -1,
                    Error = $"未找到配置：{LubanPathSettings.ConfPath}"
                };
            }

            System.IO.Directory.CreateDirectory(LubanPathSettings.OutputCodeDir);
            System.IO.Directory.CreateDirectory(LubanPathSettings.OutputDataDir);

            IsRunning = true;
            try
            {
                onLog?.Invoke("> " + BuildCommandPreview());
                var result = await Task.Run(() => RunProcess("dotnet", BuildExportArguments(false),
                    LubanPathSettings.ConfigRoot, onLog));
                if (result.Success)
                    result = await Task.Run(() => RunProcess("dotnet", BuildExportArguments(true),
                        LubanPathSettings.ConfigRoot, onLog));

                if (result.Success)
                {
                    string validatorPath = System.IO.Path.Combine(LubanPathSettings.ConfigRoot,
                        "tools", "ValidateBasicTables.cs");
                    string validatorArgs = $"run --file \"{validatorPath}\" -- \"{LubanPathSettings.OutputDataDir}\"";
                    var validation = await Task.Run(() => RunProcess("dotnet", validatorArgs,
                        LubanPathSettings.ConfigRoot, onLog));
                    if (!validation.Success)
                    {
                        validation.Error = "基础配表业务校验失败，请检查任务目标、依赖、活动时间和奖励配置。";
                        return validation;
                    }

                    var errorCodes = await Task.Run(() => RunProcess("dotnet", BuildErrorCodeArguments(),
                        LubanPathSettings.ConfigRoot, onLog));
                    if (!errorCodes.Success)
                        return errorCodes;

                    var dropdowns = await Task.Run(() => RunProcess("dotnet", BuildDropdownArguments(),
                        LubanPathSettings.ConfigRoot, onLog));
                    if (!dropdowns.Success)
                        return dropdowns;

                    if (!LubanGlobalDataCodegen.Generate())
                    {
                        result.Success = false;
                        result.Error = "GlobalData 静态字段生成失败，请检查控制台中的 Key、Type 和 Value。";
                        return result;
                    }

                    LubanConfigCodegen.Generate();
                    Game.Editor.Localization.LubanLocalizationCodegen.Generate();
                    EditorApplication.delayCall += () =>
                    {
                        AssetDatabase.Refresh();
                        onLog?.Invoke("AssetDatabase.Refresh 完成。");
                    };
                }

                return result;
            }
            finally
            {
                IsRunning = false;
            }
        }

        private static string BuildDropdownArguments()
        {
            string script = System.IO.Path.Combine(LubanPathSettings.ConfigRoot, "tools", "SyncExcelDropdowns.cs");
            return $"run --file \"{script}\" -- \"{LubanPathSettings.DatasDir}\"";
        }

        private static string BuildExportArguments(bool isServer)
        {
            string serverRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(LubanPathSettings.ConfigRoot,
                "..", "..", "Server"));
            string codeDir = isServer ? System.IO.Path.Combine(serverRoot, "Entity", "Generate", "Tables")
                : LubanPathSettings.OutputCodeDir;
            string dataDir = isServer ? System.IO.Path.Combine(serverRoot, "Config", "Tables")
                : LubanPathSettings.OutputDataDir;
            string target = isServer ? "server -c cs-dotnet-json" : "client -c cs-simple-json";
            return $"\"{LubanPathSettings.LubanDllPath}\" -t {target} -d json --validationFailAsError "
                + $"--conf \"{LubanPathSettings.ConfPath}\" -x outputCodeDir=\"{codeDir}\" "
                + $"-x outputDataDir=\"{dataDir}\"";
        }

        private static string BuildErrorCodeArguments()
        {
            string script = System.IO.Path.Combine(LubanPathSettings.ConfigRoot, "tools", "GenerateErrorCodes.cs");
            string repositoryRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(LubanPathSettings.ProjectRoot, ".."));
            return $"run --file \"{script}\" -- \"{repositoryRoot}\"";
        }

        private static LubanGenerateResult RunProcess(string fileName, string arguments, string workingDir,
            Action<string> onLog)
        {
            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    WorkingDirectory = workingDir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                using (var process = new Process { StartInfo = psi })
                {
                    process.OutputDataReceived += (_, e) =>
                    {
                        if (e.Data == null) return;
                        stdout.AppendLine(e.Data);
                        onLog?.Invoke(e.Data);
                    };
                    process.ErrorDataReceived += (_, e) =>
                    {
                        if (e.Data == null) return;
                        stderr.AppendLine(e.Data);
                        onLog?.Invoke(e.Data);
                    };

                    if (!process.Start())
                    {
                        return new LubanGenerateResult
                        {
                            Success = false,
                            ExitCode = -1,
                            Error = "无法启动 dotnet 进程，请确认已安装 .NET SDK 8+。"
                        };
                    }

                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    process.WaitForExit();

                    return new LubanGenerateResult
                    {
                        Success = process.ExitCode == 0,
                        ExitCode = process.ExitCode,
                        Output = stdout.ToString(),
                        Error = stderr.ToString()
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return new LubanGenerateResult
                {
                    Success = false,
                    ExitCode = -1,
                    Error = "启动失败：" + ex.Message + "\n请确认已安装 .NET SDK 8+，且 dotnet 在 PATH 中。"
                };
            }
        }
    }
}
