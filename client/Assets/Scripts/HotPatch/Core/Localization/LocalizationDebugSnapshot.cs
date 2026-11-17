namespace Game.Core
{
    public sealed class LocalizationDebugSnapshot
    {
        public bool IsReady;
        public GameLanguage CurrentLanguage;
        public string CurrentLanguageCode;
        public int ExportCodeCount;
        public int RowCount;
        public int RegisteredLocalizeTextCount;
        public int MissingKeyWarningCount;
    }
}
