using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using Entity.Accounts;
using Fantasy;
using Fantasy.Assembly;
using Fantasy.Serialize;
using Entry = Fantasy.Platform.Net.Entry;

namespace Main;

internal sealed class ServerLifetime : IAsyncDisposable
{
    private readonly string _processFilePath = Path.Combine(AppContext.BaseDirectory, "Main.pid.json");
    private readonly CancellationTokenSource _lifetimeCancellation = new();
    private readonly TaskCompletionSource _stopRequested = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly FileStream _processFile;
    private readonly Task _shutdownTask;

    public ServerLifetime()
    {
        // Keep the record locked so another instance cannot replace this process's identity.
        _processFile = new FileStream(_processFilePath, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var process = Process.GetCurrentProcess();
        JsonSerializer.Serialize(_processFile, new
        {
            ProcessId = process.Id,
            StartTimeUtcTicks = process.StartTime.ToUniversalTime().Ticks
        });
        _processFile.Flush();

        Console.CancelKeyPress += OnCancelKeyPress;
        _shutdownTask = WaitForShutdownAsync();
    }

    public async ValueTask DisposeAsync()
    {
        Console.CancelKeyPress -= OnCancelKeyPress;
        _lifetimeCancellation.Cancel();

        try
        {
            await _shutdownTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_lifetimeCancellation.IsCancellationRequested)
        {
        }
        finally
        {
            _lifetimeCancellation.Dispose();
            _processFile.Dispose();
            File.Delete(_processFilePath);
        }
    }

    private void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs eventArgs)
    {
        eventArgs.Cancel = true;
        _stopRequested.TrySetResult();
    }

    private async Task WaitForShutdownAsync()
    {
        using var connectionCancellation = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCancellation.Token);
        using var pipe = new NamedPipeServerStream($"Fantasy.Server.{Environment.ProcessId}", PipeDirection.In, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

        Task connectionTask = pipe.WaitForConnectionAsync(connectionCancellation.Token);
        Task signalTask = _stopRequested.Task.WaitAsync(_lifetimeCancellation.Token);
        Task completedTask = await Task.WhenAny(connectionTask, signalTask).ConfigureAwait(false);
        await completedTask.ConfigureAwait(false);
        connectionCancellation.Cancel();

        try
        {
            await connectionTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (connectionCancellation.IsCancellationRequested)
        {
        }

        Log.Info("Server shutdown requested.");
        await AccountOperations.StopAsync().ConfigureAwait(false);
        // Fantasy 2026.1.2003 can capture an already stopped Scene context during MemoryPack unload.
        // At final process exit its managed caches need no per-assembly cleanup; scenes still close normally.
        AssemblyLifecycle.Remove(SerializerManager.MemoryPackHelper);
        await Entry.Close();
        Log.Info("Server shutdown complete.");
    }
}
