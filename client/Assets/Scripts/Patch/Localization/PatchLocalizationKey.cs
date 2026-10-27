namespace Patch
{
    /// <summary>
    /// Patch 启动期文案 id（手写首版；后续与 localization.xlsx 对齐）。
    /// </summary>
    public static class PatchLocalizationKey
    {
        public const int InitPackageFailedTitle = 1001;
        public const int InitPackageRetryTitle = 1002;
        public const int CommonErrorTitle = 1003;
        public const int InitPackageRetryMessage = 1004;
        public const int InitPackageNoPackages = 1005;
        public const int InitPackageUnsupportedServerMode = 1006;
        public const int InitPackagePackageFailed = 1007;

        public const int UpdateManifestLoadTitle = 1008;
        public const int UpdateManifestMissingPackageVersion = 1009;
        public const int UpdateManifestPackageFailed = 1010;
        public const int UpdateManifestRetryMessage = 1011;

        public const int ClearCacheLoadTitle = 1012;
        public const int ClearCacheCompleteTitle = 1013;
        public const int ClearCacheFailedTitle = 1014;

        public const int CommonNoticeTitle = 1015;
        public const int CreateDownloaderLoadTitle = 1016;
        public const int CreateDownloaderPatchPrompt = 1017;

        public const int UpdateVersionLoadTitle = 1018;
        public const int UpdateVersionNetworkUnavailable = 1019;
        public const int UpdateVersionRequestingTitle = 1020;
        public const int UpdateVersionRetryMessage = 1021;

        public const int DownloadFileLoadTitle = 1022;
        public const int DownloadFileFailedMessage = 1023;
        public const int DownloadFileProgressTitle = 1024;

        public const int DownloadOverCompleteTitle = 1025;

        public const int LoadAssemblyFailedTitle = 1026;
        public const int LoadAssemblyRetryMessage = 1027;

        public const int StartGameLoadingTitle = 1028;
        public const int StartGameLoadingSceneTitle = 1029;
        public const int StartGamePackageNotFound = 1030;
        public const int StartGameSceneSuspendFailed = 1031;
        public const int StartGameSceneLoadFailed = 1032;
    }
}
