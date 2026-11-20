using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using Game.GamePlay.Model;
using Game.Logger;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public sealed class AnnouncementUIModule : BaseUIModule<AnnouncementGUI>
    {
        private int _selectedTabId;
        private string _selectedItemId;

        public AnnouncementUIModule(string moduleName) : base(moduleName)
        {
        }

        public override void Show()
        {
            if (!AnnouncementModel.Instance.HasDisplayableData)
            {
                GameLogger.Log("AnnouncementUIModule skip show, no cached announcement data.", Game.Logger.Channel.UI);
                return;
            }

            base.Show();
        }

        protected override void OnInit()
        {
        }

        protected override void AddInitEventListener()
        {
            rootGUI.BtnClose.SetClick(OnClickClose);
            rootGUI.SimpleListViewTabClass.SetSelectChangedListener(OnTabSelectChanged);
            rootGUI.SimpleListViewTabList.SetSelectChangedListener(OnItemSelectChanged);
        }

        protected override void RemoveInitEventListener()
        {
            rootGUI.BtnClose.SetClick(null);
            rootGUI.SimpleListViewTabClass.OnSelectChanged.RemoveListener(OnTabSelectChanged);
            rootGUI.SimpleListViewTabList.OnSelectChanged.RemoveListener(OnItemSelectChanged);
        }

        protected override void OnShow()
        {
            RefreshLists(shouldPreserveSelection: false);
        }

        protected override void AddShowEventListener()
        {
            RegisterEvent<AnnouncementDataChangedEvent>(OnAnnouncementDataChanged);
        }

        protected override void RemoveShowEventListener()
        {
            UnregisterEvent<AnnouncementDataChangedEvent>(OnAnnouncementDataChanged);
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        private void OnAnnouncementDataChanged(AnnouncementDataChangedEvent evt)
        {
            if (!IsShow)
                return;

            if (evt.ReadItemId != null)
            {
                RefreshReadState(evt.ReadItemId);
                return;
            }

            RefreshLists(shouldPreserveSelection: true);
        }

        private void OnTabSelectChanged(int index)
        {
            var tabRenderer = rootGUI.SimpleListViewTabClass.GetItemRenderer<AnnouncementTabData>(index);
            AnnouncementTabData tab = tabRenderer.ItemData;
            if (tab.Id == _selectedTabId)
                return;

            _selectedTabId = tab.Id;
            RefreshItemList(shouldPreserveSelection: false);
        }

        private void OnItemSelectChanged(int index)
        {
            var itemRenderer = rootGUI.SimpleListViewTabList.GetItemRenderer<AnnouncementItemViewData>(index);
            AnnouncementItemViewData item = itemRenderer.ItemData;
            if (item.Id == _selectedItemId)
                return;

            _selectedItemId = item.Id;
            RefreshDetailAsync(item).Forget();
        }

        private void OnClickClose()
        {
            Hide();
        }

        private void RefreshLists(bool shouldPreserveSelection)
        {
            IReadOnlyList<AnnouncementTabData> tabs = AnnouncementModel.Instance.GetVisibleTabs();
            rootGUI.SimpleListViewTabClass.gameObject.SetSelfActive(tabs.Count > 1);
            rootGUI.SimpleListViewTabClass.SetListDataSource<AnnouncementTabRenderer, AnnouncementTabData>(tabs);
            if (tabs.Count == 0)
            {
                _selectedTabId = default;
                SimpleListView itemList = rootGUI.SimpleListViewTabList;
                AnnouncementItemViewData[] emptyItems = Array.Empty<AnnouncementItemViewData>();
                itemList.SetListDataSource<AnnouncementItemRenderer, AnnouncementItemViewData>(emptyItems);
                ClearDetail();
                return;
            }

            int selectedIndex = 0;
            if (shouldPreserveSelection)
            {
                for (int index = 0; index < tabs.Count; index++)
                {
                    if (tabs[index].Id != _selectedTabId)
                        continue;

                    selectedIndex = index;
                    break;
                }
            }

            _selectedTabId = tabs[selectedIndex].Id;
            rootGUI.SimpleListViewTabClass.SelectIndexWithoutNotification(selectedIndex);
            RefreshItemList(shouldPreserveSelection);
        }

        private void RefreshItemList(bool shouldPreserveSelection)
        {
            IReadOnlyList<AnnouncementItemViewData> items = AnnouncementModel.Instance.GetItems(_selectedTabId);
            rootGUI.SimpleListViewTabList.SetListDataSource<AnnouncementItemRenderer, AnnouncementItemViewData>(items);
            if (items.Count == 0)
            {
                ClearDetail();
                return;
            }

            int selectedIndex = 0;
            if (shouldPreserveSelection)
            {
                for (int index = 0; index < items.Count; index++)
                {
                    if (items[index].Id != _selectedItemId)
                        continue;

                    selectedIndex = index;
                    break;
                }
            }

            AnnouncementItemViewData selectedItem = items[selectedIndex];
            _selectedItemId = selectedItem.Id;
            rootGUI.SimpleListViewTabList.SelectIndexWithoutNotification(selectedIndex);
            RefreshDetailAsync(selectedItem).Forget();
        }

        private async UniTask RefreshDetailAsync(AnnouncementItemViewData item)
        {
            try
            {
                rootGUI.TxtContent.SetRichText(true);
                rootGUI.TxtContent.SetText(item.Content);
                rootGUI.ImageFitterSpriteBanner.ApplySprite(null);

                Sprite sprite = await AnnouncementModel.Instance.GetDetailSpriteAsync(item.Id);
                if (!IsShow || item.Id != _selectedItemId)
                    return;

                rootGUI.ImageFitterSpriteBanner.ApplySprite(sprite);
                AnnouncementModel.Instance.MarkRead(item.Id);
            }
            catch (OperationCanceledException)
            {
                // 服务释放时，旧详情请求正常结束。
            }
            catch (Exception error)
            {
                GameLogger.LogError($"AnnouncementUIModule.RefreshDetailAsync failed. ItemId={item.Id}, Error={error}", Game.Logger.Channel.UI);
            }
        }

        private void RefreshReadState(string itemId)
        {
            SimpleListView itemList = rootGUI.SimpleListViewTabList;
            for (int index = 0; index < itemList.ItemCount; index++)
            {
                var itemRenderer = itemList.GetItemRenderer<AnnouncementItemViewData>(index);
                if (itemRenderer.ItemData is not AnnouncementItemViewData item || item.Id != itemId)
                    continue;

                itemRenderer.Render(item, itemRenderer.Index);
                return;
            }
        }

        private void ClearDetail()
        {
            _selectedItemId = null;
            rootGUI.TxtContent.SetText(string.Empty);
            rootGUI.ImageFitterSpriteBanner.ApplySprite(null);
        }

        private abstract class AnnouncementRowRenderer<T> : SimpleListView.ItemRenderer<T>
        {
            private TextMeshProUGUI _title;
            private GameObject _redDot;
            private GameObject _selection;

            protected TextMeshProUGUI Title => _title;

            protected GameObject RedDot => _redDot;

            protected override void OnInit()
            {
                _title = Transform.FindComponent<TextMeshProUGUI>("Label");
                _redDot = Transform.FindGameObject("RedDot");
                _selection = Transform.FindGameObject("Select");
                _selection.SetSelfActive(false);
                Transform.GetComponent<Button>().SetClick(() => DoSelect());
            }

            protected override void OnSelectedChanged(bool isSelected)
            {
                _selection.SetSelfActive(isSelected);
                _title.color = isSelected ? new Color(1f, 0.94f, 0.76f) : new Color(0.8f, 0.78f, 0.88f);
            }
        }

        private sealed class AnnouncementTabRenderer : AnnouncementRowRenderer<AnnouncementTabData>
        {
            public override void Render(AnnouncementTabData data, int index)
            {
                Title.SetText(data.Title);
                if (RedDot != null)
                    RedDot.SetSelfActive(false);
            }
        }

        private sealed class AnnouncementItemRenderer : AnnouncementRowRenderer<AnnouncementItemViewData>
        {
            public override void Render(AnnouncementItemViewData data, int index)
            {
                Title.SetText(data.Title);
                if (RedDot != null)
                    RedDot.SetSelfActive(data.ShowRedDot);
            }
        }
    }
}
