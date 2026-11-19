using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Game.Editor.Database
{
    internal static class MongoBrowserClient
    {
        private const string ResultPrefix = "DATABASE_RESULT:";

        internal static async Task<MongoBrowserResult> ExecuteAsync(string dotnetPath, string projectPath,
            MongoBrowserRequest request, CancellationToken token)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = dotnetPath,
                Arguments = "run --project \"" + projectPath + "\" --configuration Release --no-launch-profile",
                // 从临时目录查找 SDK，避免受服务端固定 SDK 版本的配置影响。
                WorkingDirectory = Path.GetTempPath(),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var process = new Process { StartInfo = startInfo })
            {
                process.Start();
                using (token.Register(() =>
                {
                    if (!process.HasExited)
                        process.Kill();
                }))
                {
                    Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                    Task<string> errorTask = process.StandardError.ReadToEndAsync();
                    await process.StandardInput.WriteAsync(JsonConvert.SerializeObject(request));
                    process.StandardInput.Close();
                    string output = await outputTask;
                    string error = await errorTask;
                    await Task.Run(() => process.WaitForExit());
                    token.ThrowIfCancellationRequested();
                    if (process.ExitCode != 0)
                        throw new InvalidOperationException(string.IsNullOrWhiteSpace(error) ? output : error);
                    int index = output.LastIndexOf(ResultPrefix, StringComparison.Ordinal);
                    if (index < 0)
                        throw new InvalidOperationException("查询工具未返回结果，请检查 .NET SDK 与 NuGet 还原输出。\n" + output);
                    return JsonConvert.DeserializeObject<MongoBrowserResult>(output.Substring(index + ResultPrefix.Length));
                }
            }
        }
    }

    internal sealed class MongoBrowserRequest
    {
        public string Operation;
        public string Connection;
        public string Database;
        public string Collection;
        public string Filter;
        public string Sort;
        public string Projection;
        public int Skip;
        public int Limit;
    }

    internal sealed class MongoBrowserResult
    {
        public string[] Names = Array.Empty<string>();
        public string[] Documents = Array.Empty<string>();
        public bool HasMore { get; set; }
        public long DeletedCount { get; set; }
    }
}
