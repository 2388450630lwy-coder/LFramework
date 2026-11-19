using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;

namespace Main;

internal static class ServerStopCommand
{
    private const int PipeTimeoutMilliseconds = 2000;
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(15);

    public static async Task<int> RunAsync()
    {
        string processFilePath = Path.Combine(AppContext.BaseDirectory, "Main.pid.json");
        if (!File.Exists(processFilePath))
        {
            Console.WriteLine("[StopServer] 没有记录中的服务器实例。");
            return 0;
        }

        using JsonDocument record = JsonDocument.Parse(File.ReadAllText(processFilePath));
        int processId = record.RootElement.GetProperty("ProcessId").GetInt32();
        Process process;
        try
        {
            process = Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            File.Delete(processFilePath);
            Console.WriteLine("[StopServer] 服务器已退出，已清理旧进程记录。");
            return 0;
        }

        using (process)
        {
            _ = process.Handle;
            string expectedExecutable = Path.Combine(AppContext.BaseDirectory,
                OperatingSystem.IsWindows() ? "Main.exe" : "Main");
            string? executable = process.MainModule?.FileName;
            bool isAppHost = executable == expectedExecutable;
            bool isDotnetHost = Path.GetFileNameWithoutExtension(executable) == "dotnet";
            long startTime = record.RootElement.GetProperty("StartTimeUtcTicks").GetInt64();
            if ((!isAppHost && !isDotnetHost) || process.StartTime.ToUniversalTime().Ticks != startTime)
            {
                Console.Error.WriteLine($"[StopServer] PID={processId} 与服务器进程记录不符，未停止任何进程。");
                return 1;
            }

            using var pipe = new NamedPipeClientStream(".", $"Fantasy.Server.{processId}",
                PipeDirection.Out, PipeOptions.Asynchronous);
            try
            {
                await pipe.ConnectAsync(PipeTimeoutMilliseconds);
                Console.WriteLine($"[StopServer] 已请求服务器正常关闭，PID={processId}。");
            }
            catch (TimeoutException)
            {
                Console.Error.WriteLine("[StopServer] 停服管道未响应。");
                if (!isAppHost)
                    return 1;
            }

            // macOS 对非子进程的退出通知可能不返回；服务端完成清理后会删除 PID 记录。
            var timer = Stopwatch.StartNew();
            while (File.Exists(processFilePath) && !process.HasExited && timer.Elapsed < ShutdownTimeout)
                await Task.Delay(100);

            if (File.Exists(processFilePath) && !process.HasExited)
            {
                // 手动通过 dotnet 启动的旧实例只通过管道停服，避免误杀其他 dotnet 程序。
                if (!isAppHost)
                {
                    Console.Error.WriteLine("[StopServer] 服务器未在限定时间内退出，未强制结束 dotnet 进程。");
                    return 1;
                }
                Console.Error.WriteLine($"[StopServer] 正常停服超时，强制结束已验证的服务器 PID={processId}。");
                process.Kill();
                process.WaitForExit(PipeTimeoutMilliseconds);
                File.Delete(processFilePath);
                return 1;
            }

            Console.WriteLine("[StopServer] 服务器已停止。");
            return 0;
        }
    }
}
