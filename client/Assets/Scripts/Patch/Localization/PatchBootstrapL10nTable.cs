using System.Collections.Generic;
using System.Text;

namespace Patch
{
    public static class PatchBootstrapL10nTable
    {
        internal readonly struct Entry
        {
            public Entry(string key, string zhCn, string zhTw, string en, string ko)
            {
                Key = key;
                ZhCn = zhCn;
                ZhTw = zhTw;
                En = en;
                Ko = ko;
            }

            public string Key { get; }

            public string ZhCn { get; }

            public string ZhTw { get; }

            public string En { get; }

            public string Ko { get; }
        }

        private static readonly Entry[] Entries =
        {
            new Entry(
                PatchLocalizationKey.InitPackageFailedTitle,
                "资源初始化失败!",
                "資源初始化失敗!",
                "Resource initialization failed!",
                "리소스 초기화에 실패했습니다!"),
            new Entry(
                PatchLocalizationKey.InitPackageRetryTitle,
                "重新初始化资源中...",
                "重新初始化資源中...",
                "Reinitializing resources...",
                "리소스를 다시 초기화하는 중..."),
            new Entry(
                PatchLocalizationKey.CommonErrorTitle,
                "错误",
                "錯誤",
                "Error",
                "오류"),
            new Entry(
                PatchLocalizationKey.HotfixConfirmButton,
                "重试",
                "重試",
                "Retry",
                "재시도"),
            new Entry(
                PatchLocalizationKey.HotfixDownloadButton, 
                "下载", 
                "下載", 
                "Download", 
                "다운로드"),
            new Entry(
                PatchLocalizationKey.HotfixViewButton,
                "退出",
                "退出",
                "Exit",
                "종료"),
            new Entry(
                PatchLocalizationKey.InitPackageRetryMessage,
                "初始化失败！点击确认重试\n{0}",
                "初始化失敗！點擊確認重試\n{0}",
                "Initialization failed. Tap OK to retry.\n{0}",
                "초기화에 실패했습니다. 확인을 눌러 다시 시도하세요.\n{0}"),
            new Entry(
                PatchLocalizationKey.InitPackageNoPackages,
                "未配置任何资源 Package。",
                "未設定任何資源 Package。",
                "No resource packages are configured.",
                "구성된 리소스 Package가 없습니다."),
            new Entry(
                PatchLocalizationKey.InitPackageUnsupportedServerMode,
                "初始化 Package [{0}] 失败：不支持的服务器模式。",
                "初始化 Package [{0}] 失敗：不支援的伺服器模式。",
                "Failed to initialize package [{0}]: unsupported server mode.",
                "Package [{0}] 초기화 실패: 지원하지 않는 서버 모드입니다."),
            new Entry(
                PatchLocalizationKey.InitPackagePackageFailed,
                "初始化 Package [{0}] 失败：{1}",
                "初始化 Package [{0}] 失敗：{1}",
                "Failed to initialize package [{0}]: {1}",
                "Package [{0}] 초기화 실패: {1}"),
            new Entry(
                PatchLocalizationKey.UpdateManifestLoadTitle,
                "更新资源清单...",
                "更新資源清單...",
                "Updating resource manifest...",
                "리소스 매니페스트 업데이트 중..."),
            new Entry(
                PatchLocalizationKey.UpdateManifestMissingPackageVersion,
                "[{0}] 缺少 PackageVersion",
                "[{0}] 缺少 PackageVersion",
                "[{0}] PackageVersion is missing.",
                "[{0}] PackageVersion이 없습니다."),
            new Entry(
                PatchLocalizationKey.UpdateManifestPackageFailed,
                "[{0}] {1}",
                "[{0}] {1}",
                "[{0}] {1}",
                "[{0}] {1}"),
            new Entry(
                PatchLocalizationKey.UpdateManifestRetryMessage,
                "用户尝试更新清单失败！点击确认重试\n\n<color=#FF0000>{0}</color>",
                "使用者嘗試更新清單失敗！點擊確認重試\n\n<color=#FF0000>{0}</color>",
                "Failed to update the manifest. Tap OK to retry.\n\n<color=#FF0000>{0}</color>",
                "매니페스트 업데이트에 실패했습니다. 확인을 눌러 다시 시도하세요.\n\n<color=#FF0000>{0}</color>"),
            new Entry(
                PatchLocalizationKey.ClearCacheLoadTitle,
                "清理未使用的缓存文件...",
                "清理未使用的快取檔案...",
                "Clearing unused cache files...",
                "사용하지 않는 캐시 파일 정리 중..."),
            new Entry(
                PatchLocalizationKey.ClearCacheCompleteTitle,
                "清理完成 即将进入游戏...",
                "清理完成 即將進入遊戲...",
                "Cleanup complete. Entering game...",
                "정리 완료. 게임으로 진입합니다..."),
            new Entry(
                PatchLocalizationKey.ClearCacheFailedTitle,
                "清理缓存失败",
                "清理快取失敗",
                "Failed to clear cache",
                "캐시 정리 실패"),
            new Entry(
                PatchLocalizationKey.CommonNoticeTitle,
                "提示",
                "提示",
                "Notice",
                "알림"),
            new Entry(
                PatchLocalizationKey.CreateDownloaderLoadTitle,
                "创建补丁下载器...",
                "創建補丁下載器...",
                "Creating patch downloader...",
                "패치 다운로더 생성 중..."),
            new Entry(
                PatchLocalizationKey.CreateDownloaderPatchPrompt,
                "发现更新补丁，共 {0} 个文件，合计 {1} MB",
                "發現更新補丁，共 {0} 個檔案，合計 {1} MB",
                "Update patch found. {0} file(s), total size {1} MB.",
                "업데이트 패치 발견. 파일 {0}개, 합계 {1} MB."),
            new Entry(
                PatchLocalizationKey.UpdateVersionLoadTitle,
                "更新静态版本文件",
                "更新靜態版本檔案",
                "Updating static version...",
                "정적 버전 파일 업데이트 중..."),
            new Entry(
                PatchLocalizationKey.UpdateVersionNetworkUnavailable,
                "当前网络不可用，请检查本地网络设置后点击确认进行重试",
                "目前網路不可用，請檢查本機網路設定後點擊確認重試",
                "Network is unavailable. Check your connection and tap OK to retry.",
                "네트워크를 사용할 수 없습니다. 연결을 확인한 뒤 확인을 눌러 다시 시도하세요."),
            new Entry(
                PatchLocalizationKey.UpdateVersionRequestingTitle,
                "正在向服务器请求版本信息中...",
                "正在向伺服器請求版本資訊中...",
                "Requesting version from server...",
                "서버에 버전 정보 요청 중..."),
            new Entry(
                PatchLocalizationKey.UpdateVersionRetryMessage,
                "用户尝试更新静态版本失败！点击确认重试,\n<color=#FF0000>{0}</color>",
                "使用者嘗試更新靜態版本失敗！點擊確認重試,\n<color=#FF0000>{0}</color>",
                "Failed to update static version. Tap OK to retry.\n<color=#FF0000>{0}</color>",
                "정적 버전 업데이트에 실패했습니다. 확인을 눌러 다시 시도하세요.\n<color=#FF0000>{0}</color>"),
            new Entry(
                PatchLocalizationKey.DownloadFileLoadTitle,
                "开始下载更新文件...",
                "開始下載更新檔案...",
                "Downloading update files...",
                "업데이트 파일 다운로드 시작..."),
            new Entry(
                PatchLocalizationKey.DownloadFileFailedMessage,
                "下载文件失败: {0}",
                "下載檔案失敗: {0}",
                "Failed to download file: {0}",
                "파일 다운로드 실패: {0}"),
            new Entry(
                PatchLocalizationKey.DownloadFileProgressTitle,
                "正在更新 Package {0}/{1}, 已更新大小{2} / 总更新大小{3}, 当前网速{4}",
                "正在更新 Package {0}/{1}, 已更新大小{2} / 總更新大小{3}, 當前網速{4}",
                "Updating package {0}/{1}, {2} / {3}, speed {4}",
                "Package {0}/{1} 업데이트 중, {2} / {3}, 속도 {4}"),
            new Entry(
                PatchLocalizationKey.DownloadOverCompleteTitle,
                "热更完成...",
                "熱更完成...",
                "Hot update complete...",
                "핫 업데이트 완료..."),
            new Entry(
                PatchLocalizationKey.LoadAssemblyFailedTitle,
                "加载程序失败!",
                "載入程式失敗!",
                "Failed to load assemblies!",
                "프로그램 로드 실패!"),
            new Entry(
                PatchLocalizationKey.LoadAssemblyRetryMessage,
                "加载程序失败！点击确认重试\n{0}",
                "載入程式失敗！點擊確認重試\n{0}",
                "Failed to load assemblies. Tap OK to retry.\n{0}",
                "프로그램 로드에 실패했습니다. 확인을 눌러 다시 시도하세요.\n{0}"),
            new Entry(
                PatchLocalizationKey.LoadAssemblyAotMetaFailed,
                "加载 AOT 元数据失败：{0}",
                "載入 AOT 元資料失敗：{0}",
                "Failed to load AOT metadata: {0}",
                "AOT 메타데이터 로드 실패: {0}"),
            new Entry(
                PatchLocalizationKey.LoadAssemblyHotUpdateFailed,
                "加载热更程序集失败：{0}",
                "載入熱更程式集失敗：{0}",
                "Failed to load hot update assembly: {0}",
                "핫 업데이트 어셈블리 로드 실패: {0}"),
            new Entry(
                PatchLocalizationKey.StartGameLoadingTitle,
                "正在加载游戏...",
                "正在載入遊戲...",
                "Loading game...",
                "게임 로드 중..."),
            new Entry(
                PatchLocalizationKey.StartGameLoadingSceneTitle,
                "正在加载游戏场景...",
                "正在載入遊戲場景...",
                "Loading game scene...",
                "게임 씬 로드 중..."),
            new Entry(
                PatchLocalizationKey.StartGamePackageNotFound,
                "找不到名为 {0} 的资源包",
                "找不到名為 {0} 的資源包",
                "Resource package not found: {0}",
                "리소스 패키지를 찾을 수 없습니다: {0}"),
            new Entry(
                PatchLocalizationKey.StartGameSceneSuspendFailed,
                "无法激活场景加载: {0}",
                "無法啟用場景載入: {0}",
                "Failed to activate scene load: {0}",
                "씬 로드를 활성화할 수 없습니다: {0}"),
            new Entry(
                PatchLocalizationKey.StartGameSceneLoadFailed,
                "加载场景失败: {0}, 错误: {1}",
                "載入場景失敗: {0}, 錯誤: {1}",
                "Failed to load scene: {0}, error: {1}",
                "씬 로드 실패: {0}, 오류: {1}"),
        };

        internal static bool TryGet(string key, out Entry entry)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Key != key)
                    continue;

                entry = Entries[i];
                return true;
            }

            entry = default;
            return false;
        }

#if UNITY_EDITOR
        public static PatchBootstrapFontBakeSets CollectFontBakeCharacterSets()
        {
            HashSet<char> mainScEn = new HashSet<char>();
            HashSet<char> zhTw = new HashSet<char>();
            HashSet<char> ko = new HashSet<char>();
            for (int i = 0; i < Entries.Length; i++)
            {
                Entry entry = Entries[i];
                AddChars(mainScEn, entry.ZhCn);
                AddChars(mainScEn, entry.En);
                AddChars(zhTw, entry.ZhTw);
                AddChars(ko, entry.Ko);
            }

            return new PatchBootstrapFontBakeSets(
                ToCharacterString(mainScEn),
                ToCharacterString(zhTw),
                ToCharacterString(ko));
        }

        private static string ToCharacterString(HashSet<char> set)
        {
            StringBuilder builder = new StringBuilder(set.Count);
            foreach (char c in set)
                builder.Append(c);

            return builder.ToString();
        }

        private static void AddChars(HashSet<char> set, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            for (int i = 0; i < text.Length; i++)
                set.Add(text[i]);
        }
#endif
    }

#if UNITY_EDITOR
    public readonly struct PatchBootstrapFontBakeSets
    {
        public PatchBootstrapFontBakeSets(string mainScEn, string zhTw, string ko)
        {
            MainScEn = mainScEn;
            ZhTw = zhTw;
            Ko = ko;
        }

        public string MainScEn { get; }

        public string ZhTw { get; }

        public string Ko { get; }
    }
#endif
}
