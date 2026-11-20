using System;
using Game.Core;
using Game.Core.UI.Internal;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using UnityEngine;

namespace Game.GamePlay.UI
{
    internal sealed class ResourceComponent : IDisposable
    {
        private const string PrefabAddress = "ResourceBar";

        private SimpleListView _listView;
        private RectTransform _view;
        private CanvasGroup _canvasGroup;
        private ResourceBarRequest _appliedRequest;
        private string _appliedOwner;
        private bool _hasAddButton;
        private bool _isLoading;
        private bool _isDisposed;

        public ResourceComponent()
        {
            UIModuleManager.PresentationChanged += Refresh;
        }

        public void Dispose()
        {
            _isDisposed = true;
            UIModuleManager.PresentationChanged -= Refresh;
            if (_view != null)
            {
                _listView.Clear();
                UIAssetLoader.ReleaseInstance(_view.gameObject);
            }
        }

        private void Refresh()
        {
            Transform uiRoot = UILayers.Instance.RootUiLayer;
            if (uiRoot == null)
                return;

            IUIModule owner = null;
            ResourceBarRequest request = null;
            (int, int) ownerOrder = (-1, -1);
            (int, int) modalOrder = (-1, -1);

            foreach (IUIModule module in UIModuleManager.GetModules())
            {
                if (module.IsDestroy || !module.IsShow || !module.IsLoaded)
                    continue;

                Transform root = module.Root;
                if (root == null || !root.gameObject.activeInHierarchy || !root.IsChildOf(uiRoot))
                    continue;

                Transform layer = root.parent;
                var order = layer == uiRoot ? (root.GetSiblingIndex(), 0)
                    : (layer.GetSiblingIndex(), root.GetSiblingIndex());
                if (module.IsModal && order.CompareTo(modalOrder) > 0)
                    modalOrder = order;

                IUIModule implementation = module is UIModuleProxy proxy ? proxy.Module : module;
                ResourceBarRequest current = (implementation as IResourceBarOwner)?.ResourceBar;
                if (current != null && order.CompareTo(ownerOrder) > 0)
                {
                    owner = module;
                    request = current;
                    ownerOrder = order;
                }
            }

            bool isCovered = modalOrder.CompareTo(ownerOrder) > 0;
            Apply(owner, request, isCovered);
        }

        private void Apply(IUIModule owner, ResourceBarRequest request, bool isCovered)
        {
            bool isVisible = request != null && request.Entries.Count > 0;
            if (_view == null)
            {
                if (isVisible && !_isLoading)
                {
                    _isLoading = true;
                    UIAssetLoader.LoadPrefab(PrefabAddress, OnPrefabLoaded);
                }

                return;
            }

            Transform anchor = request?.Anchor;
            if (!isVisible)
                anchor = UILayers.Instance.GetLayer(UILayerType.UIPool);
            else if (anchor == null)
                anchor = owner.Root.Find("Main") ?? owner.Root;
            if (_view.parent != anchor)
                _view.SetParent(anchor, false);

            string ownerName = isVisible ? owner.Name : null;
            ResourceBarRequest visibleRequest = isVisible ? request : null;
            if (_appliedRequest != visibleRequest || _appliedOwner != ownerName)
                Bind(visibleRequest, ownerName);

            _canvasGroup.interactable = !isCovered;
            _canvasGroup.blocksRaycasts = !isCovered && _hasAddButton;
            _view.gameObject.SetActive(isVisible);
        }

        private void OnPrefabLoaded(GameObject instance)
        {
            _isLoading = false;
            if (instance == null)
                return;

            if (_isDisposed)
            {
                UIAssetLoader.ReleaseInstance(instance);
                return;
            }

            _view = (RectTransform)instance.transform;
            _view.anchorMin = _view.anchorMax = _view.pivot = new Vector2(0f, 1f);
            // Match the placement of the original lobby resource bar.
            _view.anchoredPosition = new Vector2(60f, -97f);
            _canvasGroup = instance.AddComponent<CanvasGroup>();
            _listView = instance.GetComponent<SimpleListView>();
            Refresh();
        }

        private void Bind(ResourceBarRequest request, string ownerName)
        {
            _appliedRequest = request;
            _appliedOwner = ownerName;
            _hasAddButton = false;
            if (request == null)
            {
                _listView.SetListDataSource<ResourceBarItemRenderer, (ResourceBarEntry Entry, string OwnerName)>(null);
                return;
            }

            var rows = new (ResourceBarEntry Entry, string OwnerName)[request.Entries.Count];
            for (int index = 0; index < rows.Length; index++)
            {
                ResourceBarEntry entry = request.Entries[index];
                rows[index] = (entry, ownerName);
                _hasAddButton |= entry.HasAddButton;
            }

            _listView.SetListDataSource<ResourceBarItemRenderer, (ResourceBarEntry Entry, string OwnerName)>(rows);
        }
    }
}
