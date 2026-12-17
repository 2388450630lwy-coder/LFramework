using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using UnityEngine;

namespace Game.GamePlay.UI
{
    internal sealed class ResourceComponent : IDisposable
    {
        private const string PrefabAddress = "ResourceBar";
        private RectTransform _rootView;
        private SimpleListView _listView;
        private bool _isLoading;
        private bool _isDisposed;

        public ResourceComponent()
        {
            EventManager.Instance.RegisterEvent<UIModuleShownEvent>(this, OnModuleShown);
            EventManager.Instance.RegisterEvent<UIModuleHiddenEvent>(this, OnModuleHidden);
            EventManager.Instance.RegisterEvent<ResourceBarItemClickedEvent>(this, OnItemClicked);
            _isLoading = true;
            UIAssetLoader.LoadPrefab(PrefabAddress, OnPrefabLoaded);
        }
        private void OnPrefabLoaded(GameObject instance)
        {
            _isLoading = false;
            if (instance == null)
                return;

            if (_isDisposed || _rootView != null)
            {
                UIAssetLoader.ReleaseInstance(instance);
                return;
            }

            _rootView = (RectTransform)instance.transform;
            _rootView.anchorMin = _rootView.anchorMax = _rootView.pivot = new Vector2(0f, 1f);
            _rootView.anchoredPosition = new Vector2(60f, -40f);
            _listView = instance.GetComponent<SimpleListView>();
            Refresh();
        }

        public void Dispose()
        {
            _isDisposed = true;
            EventManager.Instance?.UnregisterEvent(this);
            if (_rootView == null)
                return;

            _listView.Clear();
            UIAssetLoader.ReleaseInstance(_rootView.gameObject);
        }

        private void OnModuleShown(UIModuleShownEvent evt)
        {
            Refresh();
        }

        private void OnModuleHidden(UIModuleHiddenEvent evt)
        {
            Refresh();
        }

        private void OnItemClicked(ResourceBarItemClickedEvent evt)
        {
            UIManager.Instance.Open(UIModuleName.ITEM_DETAIL_MODULE, new ItemDetailData(evt.ItemId));
        }

        private void Refresh()
        {
            ResourceBarRequest request = null;
            foreach (IUIModule module in UIManager.Instance.EnumerateVisibleModules())
            {
                ResourceBarRequest current = (module as IResourceBarOwner)?.ResourceBar;
                Transform anchor = current?.Anchor;
                // 挂载点临时隐藏时，仍在显示的模块保留资源条归属。
                if (anchor == null)
                    continue;

                if (request == null || IsAbove(anchor, request.Anchor))
                    request = current;
            }

            Apply(request);
        }

        private void Apply(ResourceBarRequest request)
        {
            bool isVisible = request != null && request.Entries.Count > 0;
            if (_rootView == null)
            {
                if (_isLoading)
                    return;

                _isLoading = true;
                UIAssetLoader.LoadPrefab(PrefabAddress, OnPrefabLoaded);
                return;
            }

            Transform anchor = isVisible ? request.Anchor : null;
            if (!isVisible && UIManager.Instance.TryGetLayer(UILayerType.UIPool, out RectTransform poolLayer))
                anchor = poolLayer;

            if (anchor != null && _rootView.parent != anchor)
                _rootView.SetParent(anchor, false);

            if (_rootView.gameObject.activeSelf != isVisible)
                _rootView.gameObject.SetActive(isVisible);

            IReadOnlyList<ResourceBarEntry> entries = isVisible ? request.Entries : null;
            if (HasSameEntries(entries))
                return;

            _listView.SetListDataSource<ResourceBarItemRenderer, ResourceBarEntry>(entries);
        }

        private bool HasSameEntries(IReadOnlyList<ResourceBarEntry> entries)
        {
            int itemCount = entries?.Count ?? 0;
            int shownCount = _listView != null ? _listView.ItemCount : 0;
            if (itemCount != shownCount)
                return false;

            for (int index = 0; index < itemCount; index++)
            {
                int shownItemId = _listView.GetItemRenderer<ResourceBarEntry>(index).ItemData.ItemId;
                if (entries[index].ItemId != shownItemId)
                    return false;
            }

            return true;
        }

        private bool IsAbove(Transform anchor, Transform other)
        {
            if (anchor == other)
                return false;

            if (anchor.IsChildOf(other))
                return true;

            if (other.IsChildOf(anchor))
                return false;

            while (anchor.parent != null && !other.IsChildOf(anchor.parent))
                anchor = anchor.parent;

            while (other.parent != null && !anchor.IsChildOf(other.parent))
                other = other.parent;

            return anchor.GetSiblingIndex() > other.GetSiblingIndex();
        }
    }
}
