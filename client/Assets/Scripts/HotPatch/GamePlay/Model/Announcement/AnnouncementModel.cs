using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.GamePlay.Service;
using Game.Logger;
using UnityEngine;

namespace Game.GamePlay.Model
{
    public sealed class AnnouncementModel : GameModel<AnnouncementModel>
    {
        private const int MinRichTextSize = 8;
        private const int MaxRichTextSize = 72;

        private static readonly Regex DisallowedTagRegex = new(
            @"<(?!\/?(?:b|color\s*=\s*#[0-9a-fA-F]{6}|size\s*=\s*\d+)\b)[^>]*>",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        private readonly List<AnnouncementTabData> _tabs = new();
        private readonly Dictionary<int, List<AnnouncementItemViewData>> _itemsByTab = new();
        private readonly Dictionary<string, AnnouncementItemViewData> _itemsById = new(StringComparer.Ordinal);
        private UniTask<AnnouncementPrepareResult> _ongoingPrepare;
        private bool _isPreparing;

        public bool HasDisplayableData
        {
            get { return _itemsById.Count > 0; }
        }

        internal AnnouncementActiveSnapshot Snapshot { get; private set; }

        protected override void OnInit()
        {
            EventManager.Instance.RegisterEvent<LanguageChangedEvent>(this, OnLanguageChanged);
        }

        public override void Dispose()
        {
            EventManager.Instance?.UnregisterEvent(this);
            Snapshot = null;
            _tabs.Clear();
            _itemsByTab.Clear();
            _itemsById.Clear();
        }

        public bool TryPrepareUiFromCache()
        {
            if (Snapshot != null)
                return HasDisplayableData;

            if (!AnnouncementService.Instance.TryLoadLocalSnapshot(out AnnouncementActiveSnapshot snapshot))
                return false;

            ApplySnapshot(snapshot);
            return HasDisplayableData;
        }

        public UniTask<AnnouncementPrepareResult> PrepareForLaunchAsync(CancellationToken cancellationToken = default)
        {
            if (!_isPreparing)
            {
                _isPreparing = true;
                _ongoingPrepare = PrepareForLaunchCoreAsync().ToAsyncLazy().Task;
            }

            return _ongoingPrepare.AttachExternalCancellation(cancellationToken);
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
            if (string.IsNullOrEmpty(itemId))
                return;

            AnnouncementService.Instance.MarkRead(itemId);
            ApplyRead(itemId);
        }

        public async UniTask<Sprite> GetDetailSpriteAsync(string itemId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TryGetItem(itemId, out AnnouncementItemViewData item))
                return null;

            string path = !string.IsNullOrEmpty(item.ContentImagePath) ? item.ContentImagePath : item.EntryImagePath;
            return await AnnouncementService.Instance.GetSpriteAsync(Snapshot?.Manifest, path, cancellationToken);
        }

        internal void ApplySnapshot(AnnouncementActiveSnapshot snapshot, GameLanguage language, long nowUnix,
            ISet<string> readIds)
        {
            Snapshot = snapshot;
            _tabs.Clear();
            _itemsByTab.Clear();
            _itemsById.Clear();

            if (snapshot?.Data != null)
            {
                Dictionary<int, AnnouncementTab> tabMap = BuildValidTabMap(snapshot.Data.tabs);
                List<AnnouncementItem> validItems = FilterValidItems(snapshot.Data.items, tabMap, nowUnix);
                BuildTabViews(tabMap, language);
                BuildItemViews(validItems, language, readIds);
                _tabs.RemoveAll(tab => !_itemsByTab.TryGetValue(tab.Id, out List<AnnouncementItemViewData> items)
                    || items.Count == 0);
            }

            EventManager.Instance?.BroadcastEvent(new AnnouncementDataChangedEvent());
        }

        private void OnLanguageChanged(LanguageChangedEvent evt)
        {
            ApplySnapshot(Snapshot);
        }

        private async UniTask<AnnouncementPrepareResult> PrepareForLaunchCoreAsync()
        {
            try
            {
                AnnouncementActiveSnapshot snapshot = await AnnouncementService.Instance.PrepareForLaunchAsync();
                ApplySnapshot(snapshot);
                return new AnnouncementPrepareResult
                {
                    ActiveVersion = snapshot?.Version,
                    HasDisplayableData = HasDisplayableData,
                };
            }
            finally
            {
                _isPreparing = false;
            }
        }

        private void ApplySnapshot(AnnouncementActiveSnapshot snapshot)
        {
            var readIds = new HashSet<string>(StringComparer.Ordinal);
            if (snapshot?.Data?.items != null)
            {
                foreach (AnnouncementItem item in snapshot.Data.items)
                {
                    if (item != null && AnnouncementService.Instance.IsRead(item.id))
                        readIds.Add(item.id);
                }
            }

            GameLanguage language = LocalizationManager.Instance?.CurrentLanguage ?? GameLanguage.ZhCN;
            ApplySnapshot(snapshot, language, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), readIds);
        }

        private void ApplyRead(string itemId)
        {
            if (!_itemsById.TryGetValue(itemId, out AnnouncementItemViewData item) || !item.ShowRedDot)
                return;

            item.ShowRedDot = false;
            EventManager.Instance?.BroadcastEvent(new AnnouncementDataChangedEvent(itemId));
        }

        private void BuildTabViews(Dictionary<int, AnnouncementTab> tabMap, GameLanguage language)
        {
            foreach (AnnouncementTab tab in tabMap.Values.OrderBy(tab => tab.sortOrder).ThenBy(tab => tab.id))
            {
                _tabs.Add(new AnnouncementTabData
                {
                    Id = tab.id,
                    Title = ResolveLocalizedText(tab.name, language),
                });
            }
        }

        private void BuildItemViews(List<AnnouncementItem> validItems, GameLanguage language, ISet<string> readIds)
        {
            foreach (AnnouncementItem item in validItems.OrderBy(item => item.sortOrder)
                         .ThenByDescending(item => item.startAt).ThenBy(item => item.id, StringComparer.Ordinal))
            {
                if (!_itemsByTab.TryGetValue(item.tabId, out List<AnnouncementItemViewData> items))
                {
                    items = new List<AnnouncementItemViewData>();
                    _itemsByTab[item.tabId] = items;
                }

                var itemData = new AnnouncementItemViewData
                {
                    Id = item.id,
                    TabId = item.tabId,
                    Title = ResolveLocalizedText(item.title, language),
                    Content = SanitizeRichText(ResolveLocalizedText(item.content, language)),
                    EntryImagePath = item.entryImage,
                    ContentImagePath = item.contentImage,
                    ShowRedDot = item.showRedDot && !readIds.Contains(item.id),
                };
                items.Add(itemData);
                _itemsById[item.id] = itemData;
            }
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

        private static List<AnnouncementItem> FilterValidItems(AnnouncementItem[] items,
            Dictionary<int, AnnouncementTab> tabMap, long nowUnix)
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

        private static string SanitizeRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            string stripped = DisallowedTagRegex.Replace(raw, string.Empty);
            return Regex.Replace(stripped, @"<size\s*=\s*(\d+)\s*>", match =>
            {
                if (!int.TryParse(match.Groups[1].Value, out int size))
                    return match.Value;

                size = Math.Min(MaxRichTextSize, Math.Max(MinRichTextSize, size));
                return $"<size={size}>";
            }, RegexOptions.CultureInvariant);
        }
    }
}
