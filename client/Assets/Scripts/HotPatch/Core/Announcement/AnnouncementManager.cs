using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Core.UI.Module;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public sealed class AnnouncementManager : GameSingleObject<AnnouncementManager>
    {
        private const int MinRichTextSize = 8;
        private const int MaxRichTextSize = 72;
        private const int ManifestSchemaVersion = 2;

        private static readonly Regex DisallowedTagRegex = new(
            @"<(?!\/?(?:b|color\s*=\s*#[0-9a-fA-F]{6}|size\s*=\s*\d+)\b)[^>]*>",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        private AnnouncementBackend _backend;
        private AnnouncementActiveSnapshot _snapshot;
        private readonly List<AnnouncementTabData> _tabs = new();
        private readonly Dictionary<int, List<AnnouncementItemViewData>> _itemsByTab = new();
        private readonly Dictionary<string, AnnouncementItemViewData> _itemsById = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> _spriteCache = new();

        private int _uiGeneration;
        private CancellationTokenSource _prepareCts;
        private UniTask<AnnouncementPrepareResult> _ongoingPrepare;
        private bool _isPreparing;

        public event Action DataChanged;

        public bool HasDisplayableData => _itemsById.Count > 0;

        protected override void OnInit()
        {
            _backend = new AnnouncementBackend();
            if (EventManager.TryGetInstance(out EventManager eventManager))
                eventManager.RegisterEvent<LanguageChangedEvent>(this, OnLanguageChanged);
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            if (EventManager.TryGetInstance(out EventManager eventManager))
                eventManager.UnregisterEvent(this);

            CancelPrepare();
            CancelUiRequests();
            ClearSprites();
            _snapshot = null;
            _tabs.Clear();
            _itemsByTab.Clear();
            _itemsById.Clear();
            _backend = null;
        }

        public void CancelUiRequests()
        {
            _uiGeneration++;
        }

        public bool TryPrepareUiFromCache()
        {
            if (_backend == null)
                return false;

            if (_snapshot != null)
                return HasDisplayableData;

            if (!_backend.TryLoadLocalSnapshot(out AnnouncementActiveSnapshot localSnapshot))
                return false;

            SetSnapshot(localSnapshot);
            return HasDisplayableData;
        }

        public async UniTask<AnnouncementPrepareResult> PrepareForLaunchAsync(CancellationToken cancellationToken = default)
        {
            if (_isPreparing)
                return await _ongoingPrepare.AttachExternalCancellation(cancellationToken);

            CancelPrepare();
            _prepareCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _isPreparing = true;
            _ongoingPrepare = PrepareFromCdnAsync(_prepareCts.Token);

            try
            {
                return await _ongoingPrepare.AttachExternalCancellation(cancellationToken);
            }
            finally
            {
                _isPreparing = false;
            }
        }

        public void Load(Action onComplete)
        {
            LoadForLaunchAsync(onComplete).Forget();
        }

        public IReadOnlyList<AnnouncementTabData> GetVisibleTabs()
        {
            return _tabs;
        }

        public IReadOnlyList<AnnouncementItemViewData> GetItems(int tabId)
        {
            if (_itemsByTab.TryGetValue(tabId, out List<AnnouncementItemViewData> items))
                return items;

            return Array.Empty<AnnouncementItemViewData>();
        }

        public bool TryGetItem(string itemId, out AnnouncementItemViewData item)
        {
            return _itemsById.TryGetValue(itemId, out item);
        }

        public void MarkRead(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || _backend == null)
                return;

            _backend.MarkRead(itemId);
            if (!_itemsById.TryGetValue(itemId, out AnnouncementItemViewData item) || !item.ShowRedDot)
                return;

            item.ShowRedDot = false;
            DataChanged?.Invoke();
        }

        public async UniTask<Sprite> GetDetailSpriteAsync(string itemId, CancellationToken cancellationToken = default)
        {
            if (!_itemsById.TryGetValue(itemId, out AnnouncementItemViewData item))
                return null;

            string path = !string.IsNullOrEmpty(item.ContentImagePath) ? item.ContentImagePath : item.EntryImagePath;
            return await LoadSpriteForPathAsync(path, cancellationToken);
        }

        public static string SanitizeRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            string stripped = DisallowedTagRegex.Replace(raw, string.Empty);
            stripped = Regex.Replace(stripped, @"<size\s*=\s*(\d+)\s*>", match =>
            {
                if (!int.TryParse(match.Groups[1].Value, out int size))
                    return match.Value;

                size = Mathf.Clamp(size, MinRichTextSize, MaxRichTextSize);
                return $"<size={size}>";
            }, RegexOptions.CultureInvariant);

            return stripped;
        }

        public void TryOpenLaunchAnnouncementAboveIfReady()
        {
            if (!TryPrepareUiFromCache() || !HasDisplayableData)
                return;

            if (!UIManager.TryGetInstance(out UIManager uiManager))
                return;

            uiManager.OpenAbove(UIModuleName.ANNOUNCEMENT_MODULE);
        }

        private async UniTaskVoid LoadForLaunchAsync(Action onComplete)
        {
            try
            {
                await PrepareForLaunchAsync();
            }
            finally
            {
                onComplete?.Invoke();
            }
        }

        private async UniTask<AnnouncementPrepareResult> PrepareFromCdnAsync(CancellationToken cancellationToken)
        {
            _backend.TryLoadLocalSnapshot(out AnnouncementActiveSnapshot localSnapshot);

            byte[] manifestBytes = await _backend.DownloadBytesAsync(_backend.BuildManifestUrl(), cancellationToken);
            if (manifestBytes == null)
                return FinishLaunchPrepare(localSnapshot);

            AnnouncementManifest manifest = _backend.DeserializeManifest(manifestBytes);
            if (!IsSupportedManifest(manifest))
            {
                GameLogger.LogError(
                    $"Announcement unsupported schema. Env={_backend.Environment}, Schema={manifest?.schemaVersion}",
                    Game.Logger.Channel.Resource);
                return FinishLaunchPrepare(localSnapshot);
            }

            if (localSnapshot != null && string.Equals(localSnapshot.Version, manifest.version, StringComparison.Ordinal))
                return FinishLaunchPrepare(localSnapshot);

            AnnouncementActiveSnapshot downloaded = await DownloadAnnouncementSnapshotAsync(manifest, manifestBytes, cancellationToken);
            if (downloaded != null)
                return FinishLaunchPrepare(downloaded);

            AnnouncementActiveSnapshot retrySnapshot = await RetryAfterManifestRefreshAsync(cancellationToken);
            if (retrySnapshot != null)
                return FinishLaunchPrepare(retrySnapshot);

            return FinishLaunchPrepare(localSnapshot);
        }

        private static bool IsSupportedManifest(AnnouncementManifest manifest)
        {
            return manifest != null && manifest.schemaVersion == ManifestSchemaVersion;
        }

        private AnnouncementPrepareResult FinishLaunchPrepare(AnnouncementActiveSnapshot snapshot)
        {
            SetSnapshot(snapshot);
            return new AnnouncementPrepareResult
            {
                ActiveVersion = snapshot?.Version,
                HasDisplayableData = HasDisplayableData,
            };
        }

        private async UniTask<AnnouncementActiveSnapshot> DownloadAnnouncementSnapshotAsync(AnnouncementManifest manifest, 
            byte[] manifestBytes, CancellationToken cancellationToken)
        {
            if (!_backend.TryGetManifestEntry(manifest, _backend.AnnouncementDataKey, out AnnouncementResourceEntry entry))
            {
                GameLogger.LogWarning(
                    $"Announcement manifest missing data key. Key={_backend.AnnouncementDataKey}, Env={_backend.Environment}",
                    Game.Logger.Channel.Resource);
                return null;
            }

            byte[] announcementBytes = await _backend.DownloadBytesAsync(_backend.BuildResourceUrl(entry.fileName), cancellationToken);
            if (announcementBytes == null)
                return null;

            if (!_backend.TryValidateEntryBytes(announcementBytes, entry, out string reason))
            {
                GameLogger.LogError($"Announcement data validation failed. Reason={reason}, Env={_backend.Environment}", Game.Logger.Channel.Resource);
                return null;
            }

            AnnouncementData data = _backend.DeserializeAnnouncement(announcementBytes);
            if (data == null)
                return null;

            if (!_backend.TrySaveSnapshot(manifest.version, manifestBytes, announcementBytes, manifest))
                return null;

            return new AnnouncementActiveSnapshot
            {
                Manifest = manifest,
                Data = data,
                Version = manifest.version,
            };
        }

        private async UniTask<AnnouncementActiveSnapshot> RetryAfterManifestRefreshAsync(CancellationToken cancellationToken)
        {
            byte[] manifestBytes = await _backend.DownloadBytesAsync(_backend.BuildManifestUrl(), cancellationToken);
            if (manifestBytes == null)
                return null;

            AnnouncementManifest manifest = _backend.DeserializeManifest(manifestBytes);
            if (!IsSupportedManifest(manifest))
                return null;

            return await DownloadAnnouncementSnapshotAsync(manifest, manifestBytes, cancellationToken);
        }

        private void SetSnapshot(AnnouncementActiveSnapshot snapshot)
        {
            _snapshot = snapshot;
            RebuildViewModels();
            DataChanged?.Invoke();
        }

        private void RebuildViewModels()
        {
            _tabs.Clear();
            _itemsByTab.Clear();
            _itemsById.Clear();
            if (_snapshot?.Data == null)
                return;

            long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            GameLanguage language = LocalizationManager.TryGetInstance(out LocalizationManager localization)
                ? localization.CurrentLanguage
                : GameLanguage.ZhCN;

            Dictionary<int, AnnouncementTab> tabMap = BuildValidTabMap(_snapshot.Data.tabs);
            List<AnnouncementItem> validItems = FilterValidItems(_snapshot.Data.items, tabMap, nowUnix);

            foreach (AnnouncementTab tab in tabMap.Values.OrderBy(t => t.sortOrder).ThenBy(t => t.id))
            {
                _tabs.Add(new AnnouncementTabData
                {
                    Id = tab.id,
                    Title = ResolveLocalizedText(tab.name, language),
                });
            }

            foreach (AnnouncementItem item in validItems
                         .OrderBy(i => i.sortOrder)
                         .ThenByDescending(i => i.startAt)
                         .ThenBy(i => i.id, StringComparer.Ordinal))
            {
                if (!_itemsByTab.TryGetValue(item.tabId, out List<AnnouncementItemViewData> list))
                {
                    list = new List<AnnouncementItemViewData>();
                    _itemsByTab[item.tabId] = list;
                }

                bool showRedDot = item.showRedDot && _backend != null && !_backend.IsRead(item.id);
                var itemData = new AnnouncementItemViewData
                {
                    Id = item.id,
                    TabId = item.tabId,
                    Title = ResolveLocalizedText(item.title, language),
                    Content = SanitizeRichText(ResolveLocalizedText(item.content, language)),
                    EntryImagePath = item.entryImage,
                    ContentImagePath = item.contentImage,
                    ShowRedDot = showRedDot,
                };
                list.Add(itemData);
                _itemsById[item.id] = itemData;
            }

            _tabs.RemoveAll(tab => !_itemsByTab.TryGetValue(tab.Id, out List<AnnouncementItemViewData> items) || items.Count == 0);
        }

        private static Dictionary<int, AnnouncementTab> BuildValidTabMap(AnnouncementTab[] tabs)
        {
            var map = new Dictionary<int, AnnouncementTab>();
            if (tabs == null)
                return map;

            foreach (AnnouncementTab tab in tabs)
            {
                if (tab == null)
                    continue;

                if (map.ContainsKey(tab.id))
                {
                    GameLogger.LogWarning($"Announcement duplicate tab id. Id={tab.id}", Game.Logger.Channel.UI);
                    continue;
                }

                map.Add(tab.id, tab);
            }

            return map;
        }

        private static List<AnnouncementItem> FilterValidItems(
            AnnouncementItem[] items, Dictionary<int, AnnouncementTab> tabMap, long nowUnix)
        {
            var result = new List<AnnouncementItem>();
            if (items == null)
                return result;

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (AnnouncementItem item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.id))
                    continue;

                if (!seenIds.Add(item.id))
                {
                    GameLogger.LogWarning($"Announcement duplicate item id. Id={item.id}", Game.Logger.Channel.UI);
                    continue;
                }

                if (!tabMap.ContainsKey(item.tabId))
                {
                    GameLogger.LogWarning($"Announcement invalid tabId. Id={item.id}, TabId={item.tabId}", Game.Logger.Channel.UI);
                    continue;
                }

                if (item.startAt >= item.endAt)
                {
                    GameLogger.LogWarning($"Announcement invalid time range. Id={item.id}", Game.Logger.Channel.UI);
                    continue;
                }

                if (item.startAt > nowUnix || nowUnix >= item.endAt)
                    continue;

                result.Add(item);
            }

            return result;
        }

        private static string ResolveLocalizedText(AnnouncementLocalizedText text, GameLanguage language)
        {
            if (text == null)
                return string.Empty;

            string primary = language switch
            {
                GameLanguage.ZhTW => text.cht,
                GameLanguage.ZhCN => text.cht,
                GameLanguage.En => text.en,
                GameLanguage.Ko => text.kr,
                _ => text.cht,
            };

            if (!string.IsNullOrEmpty(primary))
                return primary;
            if (!string.IsNullOrEmpty(text.cht))
                return text.cht;
            if (!string.IsNullOrEmpty(text.en))
                return text.en;
            if (!string.IsNullOrEmpty(text.kr))
                return text.kr;

            return string.Empty;
        }

        private async UniTask<Sprite> LoadSpriteForPathAsync(string pathInJson, CancellationToken cancellationToken)
        {
            if (_snapshot?.Manifest == null || string.IsNullOrEmpty(pathInJson))
                return null;

            if (!_backend.TryResolveFileEntry(_snapshot.Manifest, pathInJson, out AnnouncementResourceEntry entry))
                return null;

            if (_spriteCache.TryGetValue(entry.FileHash, out Sprite cached))
                return cached;

            int generation = _uiGeneration;
            if (!_backend.TryReadImageBytes(entry.FileHash, out byte[] bytes))
            {
                bytes = await _backend.DownloadBytesAsync(_backend.BuildResourceUrl(entry.fileName), cancellationToken);
                if (bytes != null && _backend.TryValidateEntryBytes(bytes, entry, out _))
                    _backend.TryWriteImageBytes(entry.FileHash, bytes);
            }

            if (generation != _uiGeneration || bytes == null)
                return null;

            Sprite sprite = CreateSprite(entry.FileHash, bytes);
            if (sprite != null)
                _spriteCache[entry.FileHash] = sprite;

            return sprite;
        }

        private Sprite CreateSprite(string fileHash, byte[] bytes)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }

            texture.name = $"Announcement_{fileHash}";
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void ClearSprites()
        {
            foreach (Sprite sprite in _spriteCache.Values)
            {
                if (sprite == null)
                    continue;

                if (sprite.texture != null)
                    UnityEngine.Object.Destroy(sprite.texture);

                UnityEngine.Object.Destroy(sprite);
            }

            _spriteCache.Clear();
        }

        private void CancelPrepare()
        {
            _prepareCts?.Cancel();
            _prepareCts?.Dispose();
            _prepareCts = null;
        }

        private void OnLanguageChanged(LanguageChangedEvent _)
        {
            RebuildViewModels();
            DataChanged?.Invoke();
        }
    }
}
