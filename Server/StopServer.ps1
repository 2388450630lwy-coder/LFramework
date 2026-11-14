param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [ValidateRange(1, 300)]
    [int]$TimeoutSeconds = 15
)

$ErrorActionPreference = 'Stop'
$serverOutput = Join-Path $PSScriptRoot "Main\bin\$Configuration\net10.0"
$processFilePath = Join-Path $serverOutput 'Main.pid.json'
$expectedExecutable = [IO.Path]::GetFullPath((Join-Path $serverOutput 'Main.exe'))

if (-not (Test-Path -LiteralPath $processFilePath)) {
    Write-Output "[StopServer] No recorded $Configuration server instance."
    exit 0
}

$record = Get-Content -LiteralPath $processFilePath -Raw | ConvertFrom-Json
$serverProcess = Get-Process -Id $record.ProcessId -ErrorAction SilentlyContinue
if ($null -eq $serverProcess) {
    Remove-Item -LiteralPath $processFilePath
    Write-Output '[StopServer] Removed stale process record; server already exited.'
    exit 0
}

# Hold the process handle before checking identity so PID reuse cannot change the target.
$null = $serverProcess.Handle
if ($serverProcess.Path -ne $expectedExecutable -or
    $serverProcess.StartTime.ToUniversalTime().Ticks -ne $record.StartTimeUtcTicks) {
    throw "[StopServer] PID $($record.ProcessId) no longer identifies this server. No process was stopped."
}

$pipe = [IO.Pipes.NamedPipeClientStream]::new('.', "Fantasy.Server.$($record.ProcessId)",
    [IO.Pipes.PipeDirection]::Out)
try {
    $pipe.Connect(2000)
    Write-Output "[StopServer] Requested graceful shutdown of PID=$($record.ProcessId)."
}
catch [TimeoutException] {
    Write-Warning '[StopServer] Shutdown pipe did not respond; waiting before forced shutdown.'
}
finally {
    $pipe.Dispose()
}

if (-not $serverProcess.WaitForExit($TimeoutSeconds * 1000)) {
    Write-Warning "[StopServer] Shutdown timed out; terminating verified PID=$($record.ProcessId)."
    $serverProcess.Kill()
    $serverProcess.WaitForExit()
    Remove-Item -LiteralPath $processFilePath -ErrorAction SilentlyContinue
}

Write-Output "[StopServer] Server exited. ExitCode=$($serverProcess.ExitCode)."
exit $serverProcess.ExitCode
