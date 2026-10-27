namespace Game.Editor.Server
{
    public readonly struct FantasyServerExportResult
    {
        public FantasyServerExportResult(bool success, string logText, int exitCode)
        {
            Success = success;
            LogText = logText ?? string.Empty;
            ExitCode = exitCode;
        }

        public bool Success { get; }

        public string LogText { get; }

        public int ExitCode { get; }
    }
}
