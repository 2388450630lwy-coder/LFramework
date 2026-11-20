using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Xml.Linq;
using Fantasy.Platform.Net;
using Hotfix.Accounts;
using NLog;
using NLog.Config;
using NLog.Targets;
using NLog.Targets.Wrappers;
using Process = System.Diagnostics.Process;

if (args is ["--hold"])
{
    await Task.Delay(Timeout.Infinite);
    return;
}

if (args is ["--drop-test-database", string databaseName])
{
    await AccountFlowChecks.DropTestDatabaseAsync(databaseName);
    return;
}

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: Server.Checks <server-root>");
    Environment.ExitCode = 1;
    return;
}

string mainExecutable = OperatingSystem.IsWindows() ? "Main.exe" : "Main";
string checkExecutable = OperatingSystem.IsWindows() ? "Server.Checks.exe" : "Server.Checks";
string serverRoot = Path.GetFullPath(args[0]);
string testRoot = Path.Combine(Path.GetTempPath(), $"Fantasy.Server.Checks.{Guid.NewGuid():N}");
Directory.CreateDirectory(testRoot);
LogManager.ThrowConfigExceptions = true;
await using var accountChecks = new AccountFlowChecks();

try
{
    string tables = Path.Combine(serverRoot, "Config", "Tables");
    ItemUseChecks.Run(tables);
    PlayerInitialData.Initialize(tables);
    foreach (string configuration in new[] { "Debug", "Release" })
    {
        string output = Path.Combine(serverRoot, "Main", "bin", configuration, "net10.0");
        Check(File.ReadAllText(Path.Combine(serverRoot, "Fantasy.config"))
            == File.ReadAllText(Path.Combine(output, "Fantasy.config")), $"{configuration} config matches shared source");
    }

    CheckLogging(ProcessMode.Develop);
    CheckLogging(ProcessMode.Release);
    if (OperatingSystem.IsWindows())
        File.Copy(Path.Combine(serverRoot, "StopServer.ps1"), Path.Combine(testRoot, "StopServer.ps1"));
    await CheckServerAsync("Debug", "Develop");
    await CheckServerAsync("Release", "Release");
    await CheckUnavailableDatabaseAsync();
    await CheckFailedStartupAsync();
    await CheckProcessIdentityAsync();
    await CheckForcedStopAsync();
    Console.WriteLine("All server checks passed.");
}
finally
{
    LogManager.Shutdown();
    string temporaryRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()))
        + Path.DirectorySeparatorChar;
    if (!Path.GetFullPath(testRoot).StartsWith(temporaryRoot, StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException("Refusing to remove a directory outside the temporary folder.");
    }
    Directory.Delete(testRoot, true);
}

void CheckLogging(ProcessMode mode)
{
    var config = new XmlLoggingConfiguration(Path.Combine(serverRoot, "Main", "NLog.config"));
    string logDirectory = Path.Combine(testRoot, "logging", mode.ToString());
    var files = config.AllTargets.OfType<WrapperTargetBase>()
        .Where(target => target.WrappedTarget is FileTarget)
        .ToDictionary(target => target.Name, target => (FileTarget)target.WrappedTarget!);
    foreach (var (name, target) in files)
    {
        target.FileName = Path.Combine(logDirectory, name + ".log");
        Check(target.ArchiveAboveSize == 20971520 && target.MaxArchiveFiles == 30 && target.MaxArchiveDays == 14,
            $"{target.Name} archive policy");
    }

    var errorTarget = files["ServerError"];
    errorTarget.ArchiveAboveSize = 256;
    errorTarget.MaxArchiveFiles = 2;
    LogManager.Configuration = config;
    var logger = new Fantasy.NLog("Server");
    logger.Initialize("Checks", mode);
    logger.Trace("trace-check");
    logger.Debug("debug-check");
    logger.Info("info-check");
    logger.Warning("warning-check");
    logger.Error("error-check");
    logger.Fatal("fatal-check");
    LogManager.Flush();

    using var errorStream = new FileStream(Path.Combine(logDirectory, "ServerError.log"), FileMode.Open,
        FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    using var errorReader = new StreamReader(errorStream);
    Check(errorReader.ReadToEnd().Contains("[FATAL] fatal-check"),
        $"{mode} Fatal reaches the error file");
    Check(File.Exists(Path.Combine(logDirectory, "ServerDebug.log")) == (mode == ProcessMode.Develop),
        $"{mode} Debug filtering");
    Check(File.Exists(Path.Combine(logDirectory, "ServerTrace.log")) == (mode == ProcessMode.Develop),
        $"{mode} Trace filtering");

    config.RemoveRuleByName("ConsoleError");
    LogManager.ReconfigExistingLoggers();
    for (int index = 0; index < 6; index++)
    {
        logger.Error(new string('x', 512));
        LogManager.Flush();
    }
    LogManager.Configuration = null;
    string[] archives = Directory.GetFiles(logDirectory, "ServerError*.log");
    Check(archives.Length == 2, $"{mode} archive count is bounded: {string.Join(", ", archives.Select(Path.GetFileName))}");
    Console.WriteLine($"PASS: {mode} log filtering, Fatal output and archive cleanup");
}

async Task CheckServerAsync(string configuration, string mode)
{
    string source = Path.Combine(serverRoot, "Main", "bin", configuration, "net10.0");
    string output = Path.Combine(testRoot, "Main", "bin", configuration, "net10.0");
    Directory.CreateDirectory(output);
    foreach (string file in Directory.GetFiles(source))
    {
        File.Copy(file, Path.Combine(output, Path.GetFileName(file)));
    }
    string tablesDirectory = Path.Combine(output, "Config", "Tables");
    Directory.CreateDirectory(tablesDirectory);
    foreach (string file in Directory.EnumerateFiles(Path.Combine(source, "Config", "Tables"), "*.json"))
    {
        File.Copy(file, Path.Combine(tablesDirectory, Path.GetFileName(file)));
    }

    var document = XDocument.Load(Path.Combine(output, "Fantasy.config"));
    var scene = document.Descendants().Single(element => element.Name.LocalName == "scene");
    var database = document.Descendants().Single(element => element.Name.LocalName == "database");
    database.SetAttributeValue("dbName", accountChecks.DatabaseName);
    database.SetAttributeValue("dbConnection", accountChecks.ConnectionString);
    using var outerListener = new TcpListener(IPAddress.Loopback, 0);
    using var innerListener = new TcpListener(IPAddress.Loopback, 0);
    outerListener.Start();
    innerListener.Start();
    int outerPort = ((IPEndPoint)outerListener.LocalEndpoint).Port;
    scene.SetAttributeValue("outerPort", outerPort);
    scene.SetAttributeValue("innerPort", ((IPEndPoint)innerListener.LocalEndpoint).Port);
    document.Save(Path.Combine(output, "Fantasy.config"));
    outerListener.Stop();
    innerListener.Stop();

    using Process server = StartProcess(Path.Combine(output, mainExecutable), "--m", mode, "--pid", "1");
    Task<string> stdout = server.StandardOutput.ReadToEndAsync();
    Task<string> stderr = server.StandardError.ReadToEndAsync();
    try
    {
        bool isConnected = false;
        for (int attempt = 0; attempt < 100 && !server.HasExited; attempt++)
        {
            using var client = new TcpClient();
            try
            {
                await client.ConnectAsync(IPAddress.Loopback, outerPort);
                isConnected = true;
                break;
            }
            catch (SocketException)
            {
                await Task.Delay(100);
            }
        }
        if (server.HasExited)
        {
            throw new InvalidOperationException($"{configuration} startup failed: {await stdout}\n{await stderr}");
        }
        Check(isConnected, $"{configuration} Gate accepts TCP connections");
        await accountChecks.CheckAsync(outerPort, isRestart: configuration == "Release");
        if (configuration == "Debug")
        {
            await accountChecks.CheckPendingWriteShutdownAsync(outerPort, server.Id);
        }
        int stopExitCode = await RunStopAsync(configuration);
        if (stopExitCode != 0)
        {
            string logsDirectory = Path.Combine(testRoot, "Main", "bin", configuration, "Logs", "Server");
            string details = string.Join("\n", Directory.GetFiles(logsDirectory, "*.log", SearchOption.AllDirectories)
                .Select(File.ReadAllText));
            throw new InvalidOperationException($"{configuration} stop failed: {await stdout}\n{await stderr}\n{details}");
        }
        await server.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Check(server.ExitCode == 0, $"{configuration} exits normally");
        Check(!File.Exists(Path.Combine(output, "Main.pid.json")), $"{configuration} removes its PID record");
        Check(string.IsNullOrWhiteSpace(await stderr), $"{configuration} has no startup errors");
        if (mode == "Release")
        {
            Check(string.IsNullOrWhiteSpace(await stdout), "Release console output is disabled");
        }

        string logs = Path.Combine(testRoot, "Main", "bin", configuration, "Logs", "Server");
        string info = Directory.GetFiles(logs, "*.Info.log", SearchOption.AllDirectories).Single();
        Check(File.ReadAllText(info).Contains("Server shutdown complete."), $"{configuration} flushes shutdown logs");
        Console.WriteLine($"PASS: {configuration} TCP startup and graceful stop");
    }
    finally
    {
        if (!server.HasExited)
        {
            server.Kill();
            await server.WaitForExitAsync();
        }
    }
}

async Task CheckFailedStartupAsync()
{
    string output = Path.Combine(testRoot, "Main", "bin", "Release", "net10.0");
    File.WriteAllText(Path.Combine(output, "Fantasy.config"), "<invalid />");
    using Process server = StartProcess(Path.Combine(output, mainExecutable), "--m", "Release", "--pid", "1");
    Task<string> stdout = server.StandardOutput.ReadToEndAsync();
    Task<string> stderr = server.StandardError.ReadToEndAsync();
    await server.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
    await Task.WhenAll(stdout, stderr);
    Check(server.ExitCode == 1, "Invalid configuration returns a failure exit code");
    string errors = string.Join("\n", Directory.GetFiles(Path.Combine(testRoot, "Main", "bin", "Release", "Logs"),
        "*.Error.log", SearchOption.AllDirectories).Select(File.ReadAllText));
    Check(errors.Contains("[FATAL] Server terminated unexpectedly."), "Startup Fatal is flushed");
    Check(!File.Exists(Path.Combine(output, "Main.pid.json")), "Failed startup removes its PID record");
    Console.WriteLine("PASS: failed startup exit code, Fatal log and cleanup");
}

async Task CheckUnavailableDatabaseAsync()
{
    string output = Path.Combine(testRoot, "Main", "bin", "Release", "net10.0");
    string configPath = Path.Combine(output, "Fantasy.config");
    string originalConfig = File.ReadAllText(configPath);
    var config = XDocument.Parse(originalConfig);
    using var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    int unusedPort = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    config.Descendants().Single(element => element.Name.LocalName == "database").SetAttributeValue("dbConnection",
        $"mongodb://127.0.0.1:{unusedPort}/?serverSelectionTimeoutMS=300&connectTimeoutMS=300");
    config.Save(configPath);
    using Process server = StartProcess(Path.Combine(output, mainExecutable), "--m", "Release", "--pid", "1");
    Task<string> stdout = server.StandardOutput.ReadToEndAsync();
    Task<string> stderr = server.StandardError.ReadToEndAsync();
    try
    {
        await server.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
        await stdout;
        Check(server.ExitCode == 1 && (await stderr).Contains("AccountDatabaseStartup"),
            "An unavailable database fails startup before Gate opens");
        Check(!File.Exists(Path.Combine(output, "Main.pid.json")), "Database startup failure cleans the PID record");
        Console.WriteLine("PASS: unavailable database fails startup with a bounded timeout");
    }
    finally
    {
        if (!server.HasExited)
        {
            server.Kill();
            await server.WaitForExitAsync();
        }
        File.WriteAllText(configPath, originalConfig);
    }
}

async Task CheckProcessIdentityAsync()
{
    string marker = Path.Combine(testRoot, "Main", "bin", "Release", "net10.0", "Main.pid.json");
    using var current = Process.GetCurrentProcess();
    File.WriteAllText(marker, JsonSerializer.Serialize(new
    {
        ProcessId = current.Id,
        StartTimeUtcTicks = current.StartTime.ToUniversalTime().Ticks
    }));
    Check(await RunStopAsync("Release", isFailureExpected: true) != 0,
        "Stop refuses a PID belonging to another executable");
    File.WriteAllText(marker, "{\"ProcessId\":2147483647,\"StartTimeUtcTicks\":0}");
    Check(await RunStopAsync("Release") == 0 && !File.Exists(marker), "Stop cleans stale PID records");
    Console.WriteLine("PASS: process identity checks and stale PID cleanup");
}

async Task CheckForcedStopAsync()
{
    string output = Path.Combine(testRoot, "Main", "bin", "Release", "net10.0");
    foreach (string file in Directory.GetFiles(AppContext.BaseDirectory, "Server.Checks.*"))
    {
        File.Copy(file, Path.Combine(output, Path.GetFileName(file)), true);
    }
    File.Copy(Path.Combine(AppContext.BaseDirectory, checkExecutable), Path.Combine(output, mainExecutable), true);

    using Process server = StartProcess(Path.Combine(output, mainExecutable), "--hold");
    string marker = Path.Combine(output, "Main.pid.json");
    try
    {
        File.WriteAllText(marker, JsonSerializer.Serialize(new { ProcessId = server.Id, StartTimeUtcTicks = 0 }));
        Check(await RunStopAsync("Release", isFailureExpected: true) != 0 && !server.HasExited,
            "Stop refuses a reused PID with a different start time");
        File.WriteAllText(marker, JsonSerializer.Serialize(new
        {
            ProcessId = server.Id,
            StartTimeUtcTicks = server.StartTime.ToUniversalTime().Ticks
        }));
        await RunStopAsync("Release", timeoutSeconds: 1, isFailureExpected: true);
        await server.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Check(!File.Exists(marker), "Timeout fallback stops only the verified process");
        Console.WriteLine("PASS: start-time identity check and forced-stop fallback");
    }
    finally
    {
        if (!server.HasExited)
        {
            server.Kill();
            await server.WaitForExitAsync();
        }
    }
}

async Task<int> RunStopAsync(string configuration, int timeoutSeconds = 15, bool isFailureExpected = false)
{
    using Process stop = OperatingSystem.IsWindows()
        ? StartProcess("powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
            Path.Combine(testRoot, "StopServer.ps1"), "-Configuration", configuration, "-TimeoutSeconds",
            timeoutSeconds.ToString())
        : StartProcess("dotnet", Path.Combine(testRoot, "Main", "bin", configuration, "net10.0", "Main.dll"), "--stop");
    Task<string> stdout = stop.StandardOutput.ReadToEndAsync();
    Task<string> stderr = stop.StandardError.ReadToEndAsync();
    await stop.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20));
    await Task.WhenAll(stdout, stderr);
    if (stop.ExitCode != 0 && !isFailureExpected)
    {
        Console.WriteLine($"Stop exit {stop.ExitCode}: {await stdout}\n{await stderr}");
    }
    return stop.ExitCode;
}

static Process StartProcess(string executable, params string[] arguments)
{
    var startInfo = new ProcessStartInfo(executable)
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    foreach (string argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }
    return Process.Start(startInfo)!;
}

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
