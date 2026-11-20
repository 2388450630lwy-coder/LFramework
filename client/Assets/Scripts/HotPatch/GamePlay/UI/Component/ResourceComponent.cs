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
        private RectTransform _rootView;
        private SimpleListView _listView;
        private bool _isDisposed;

        public ResourceComponent()
        {
            EventManager.Instance.RegisterEvent<UIModuleShownEvent>(this, OnModuleShown);
            EventManager.Instance.RegisterEvent<UIModuleHiddenEvent>(this, OnModuleHidden);
            UIAssetLoader.LoadPrefab(PrefabAddress, OnPrefabLoaded);
        }
        private void OnPrefabLoaded(GameObject instance)
        {
            if (instance == null)
                return;

            if (_isDisposed)
            {
                UIAssetLoader.ReleaseInstance(instance);
                return;
            }

            _rootView = (RectTransform)instance.transform;
            _rootView.anchorMin = _rootView.anchorMax = _rootView.pivot = new Vector2(0f, 1f);
            _rootView.anchoredPosition = new Vector2(60f, -97f);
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

        private void Refresh()
        {
            Transform uiRoot = UILayers.Instance.RootUiLayer;
            if (uiRoot == null)
                return;

            ResourceBarRequest request = null;
            (int, int) ownerOrder = (-1, -1);

            foreach (IUIModule module in UIModuleManager.GetModules())
            {
                if (module.IsDestroy || !module.IsShow || !module.IsLoaded)
                    continue;

                ResourceBarRequest current = ((module is UIModuleProxy proxy ? proxy.Module : module) as IResourceBarOwner)?.ResourceBar;
                Transform root = current?.Root;
                if (root == null || !root.gameObject.activeInHierarchy || !root.IsChildOf(uiRoot))
                    continue;

                Transform layer = root.parent;
                var order = layer == uiRoot ? (root.GetSiblingIndex(), 0)
                    : (layer.GetSiblingIndex(), root.GetSiblingIndex());

                if (order.CompareTo(ownerOrder) <= 0)
                    continue;

                request = current;
                ownerOrder = order;
            }

            Apply(request);
        }

        private void Apply(ResourceBarRequest request)
        {
            bool isVisible = request != null && request.Entries.Count > 0;
            if (_rootView == null)
            {
                UIAssetLoader.LoadPrefab(PrefabAddress, OnPrefabLoaded);
                return;
            }

            var anchor = isVisible ? request.Root: UILayers.Instance.GetLayer(UILayerType.UIPool);
            if (_rootView.parent != anchor)
                _rootView.SetParent(anchor, false);

            _rootView.gameObject.SetActive(isVisible);
            _listView.SetListDataSource<ResourceBarItemRenderer, ResourceBarEntry>(request?.Entries);
        }
    }
}
