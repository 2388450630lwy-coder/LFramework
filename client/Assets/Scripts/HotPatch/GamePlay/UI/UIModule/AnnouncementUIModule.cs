using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using Game.Logger;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public sealed class AnnouncementUIModule : BaseUIModule<AnnouncementGUI>
    {
        private CancellationTokenSource _uiCts;
        private int _bindGeneration;
        private int _selectedTabId;
        private string _selectedItemId;

        public AnnouncementUIModule(string moduleName) : base(moduleName)
        {
        }

        public override void Show()
        {
            if (AnnouncementManager.Instance == null || !AnnouncementManager.Instance.TryPrepareUiFromCache())
            {
                GameLogger.Log("AnnouncementUIModule skip show, no cached announcement data.", Game.Logger.Channel.UI);
                return;
            }

            base.Show();
        }

        protected override void OnInit()
        {
            rootGUI.BtnClose.SetClick(OnClickClose);

            if (AnnouncementManager.Instance != null)
                AnnouncementManager.Instance.DataChanged += OnAnnouncementDataChanged;
        }

        protected override void OnShow()
        {
            _uiCts?.Cancel();
            _uiCts?.Dispose();
            _uiCts = new CancellationTokenSource();
            _bindGeneration++;
            BindLists();
            SelectDefaultTabAndItem();
        }

        protected override void OnHide()
        {
            AnnouncementManager.Instance?.CancelUiRequests();
            _uiCts?.Cancel();
        }

        protected override void OnDispose()
        {
            rootGUI.BtnClose.SetClick(null);
    
            if (AnnouncementManager.Instance != null)
                AnnouncementManager.Instance.DataChanged -= OnAnnouncementDataChanged;

            _uiCts?.Cancel();
            _uiCts?.Dispose();
            _uiCts = null;
        }

        private void BindLists()
        {
            IReadOnlyList<AnnouncementTabData> tabs = AnnouncementManager.Instance?.GetVisibleTabs();
            rootGUI.SimpleListViewTabClass.gameObject.SetSelfActive(tabs != null && tabs.Count > 1);
            rootGUI.SimpleListViewTabClass.SetListRenderer<AnnouncementRowRenderer>();
            rootGUI.SimpleListViewTabClass.SetSelectChangedListener(OnTabSelectChanged);
            rootGUI.SimpleListViewTabClass.SetListDataSource(new List<AnnouncementTabData>(tabs));

            RefreshItemList();
        }

        private void RefreshItemList()
        {
            rootGUI.SimpleListViewTabList.SetListRenderer<AnnouncementRowRenderer>();
            rootGUI.SimpleListViewTabList.SetSelectChangedListener(OnItemSelectChanged);

            IReadOnlyList<AnnouncementItemViewData> items = _selectedTabId != 0 ? AnnouncementManager.Instance?.GetItems(_selectedTabId)
                : Array.Empty<AnnouncementItemViewData>();

            rootGUI.SimpleListViewTabList.SetListDataSource(new List<AnnouncementItemViewData>(items));
        }

        private void SelectDefaultTabAndItem()
        {
            IReadOnlyList<AnnouncementTabData> tabs = AnnouncementManager.Instance?.GetVisibleTabs();
            if (tabs == null || tabs.Count == 0)
                return;

            _selectedTabId = tabs[0].Id;
            rootGUI.SimpleListViewTabClass.SetListSelectIndex(0);

            IReadOnlyList<AnnouncementItemViewData> items = AnnouncementManager.Instance?.GetItems(_selectedTabId);
            if (items == null || items.Count == 0)
                return;

            _selectedItemId = items[0].Id;
            rootGUI.SimpleListViewTabList.SetListSelectIndex(0);

            RefreshDetailAsync(items[0].Id).Forget();
        }

        private void OnTabSelectChanged(int index, SimpleListView.BaseItemRenderer renderer)
        {
            if (renderer?.Data is not AnnouncementTabData tab)
                return;

            _selectedTabId = tab.Id;
            RefreshItemList();

            IReadOnlyList<AnnouncementItemViewData> items = AnnouncementManager.Instance?.GetItems(_selectedTabId);
            if (items == null || items.Count == 0)
                return;

            _selectedItemId = items[0].Id;
            rootGUI.SimpleListViewTabList.SetListSelectIndex(0);

            RefreshDetailAsync(_selectedItemId).Forget();
        }

        private void OnItemSelectChanged(int index, SimpleListView.BaseItemRenderer renderer)
        {
            if (renderer?.Data is not AnnouncementItemViewData item)
                return;

            _selectedItemId = item.Id;
            RefreshDetailAsync(item.Id).Forget();
        }

        private async UniTaskVoid RefreshDetailAsync(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return;

            if (!AnnouncementManager.Instance.TryGetItem(itemId, out AnnouncementItemViewData item))
                return;

            int generation = _bindGeneration;
            CancellationToken token = _uiCts?.Token ?? CancellationToken.None;

            rootGUI.TxtContent.SetRichText(true);
            rootGUI.TxtContent.SetText(item.Content);

            Sprite detailSprite = await AnnouncementManager.Instance.GetDetailSpriteAsync(itemId, token);
            if (generation != _bindGeneration || token.IsCancellationRequested)
                return;

            rootGUI.ImageFitterSpriteBanner.ApplySprite(detailSprite);
            AnnouncementManager.Instance?.MarkRead(itemId);
        }

        private void OnAnnouncementDataChanged()
        {
            if (!_isShow)
                return;

            BindLists();
        }

        private void OnClickClose()
        {
            Hide();
        }

        private sealed class AnnouncementRowRenderer : SimpleListView.BaseItemRenderer
        {
            private TextMeshProUGUI _title;
            private GameObject _redDot;

            protected override void OnInit()
            {
                _title = Transform.FindComponent<TextMeshProUGUI>("Label");
                _redDot = Transform.FindGameObject("RedDot");
                Transform.GetComponent<Button>().SetClick(() => DoSelect());
            }

            public override void Render(object data, int index)
            {
                if (data is AnnouncementTabData tab)
                {
                    _title.SetText(tab.Title);
                    if (_redDot != null)
                        _redDot.SetSelfActive(false);
                    return;
                }

                if (data is AnnouncementItemViewData item)
                {
                    _title.SetText(item.Title);
                    if (_redDot != null)
                        _redDot.SetSelfActive(item.ShowRedDot);
                }
            }
        }
    }
}
