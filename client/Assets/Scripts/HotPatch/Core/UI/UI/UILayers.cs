using System.Collections.Generic;
using Game.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
    public enum UILayerType
    {
        Root,
        Base,
        Middle,
        Popup,
        Top,
        Guide,
        Loading,
        UIPool,
    }

    public sealed class UILayers
    {
        private const string BaseLayerName = "BaseLayer";
        private const string MiddleLayerName = "MiddleLayer";
        private const string PopupLayerName = "PopupLayer";
        private const string TopLayerName = "TopLayer";
        private const string GuideLayerName = "GuideLayer";
        private const string LoadingLayerName = "LoadingLayer";
        private const string PoolLayerName = "UIPoolLayer";

        private RectTransform _rootUiLayer;
        private Dictionary<UILayerType, RectTransform> _layers;

        public RectTransform RootUiLayer => _rootUiLayer;

        public void BindUiRoot(GameObject uiRootInstance)
        {
            if (uiRootInstance == null)
            {
                GameLogger.LogError("UILayers.BindUiRoot failed, instance is null.", Channel.UI);
                return;
            }

            if (uiRootInstance.transform is not RectTransform rootRect)
            {
                GameLogger.LogError("UILayers.BindUiRoot failed, root is not RectTransform.", Channel.UI);
                return;
            }

            rootRect.localScale = Vector3.one;
            _rootUiLayer = rootRect;

            _layers = new Dictionary<UILayerType, RectTransform>
            {
                [UILayerType.Root]      = _rootUiLayer,
                [UILayerType.Base]      = GetOrCreateLayer(BaseLayerName),
                [UILayerType.Middle]    = GetOrCreateLayer(MiddleLayerName),
                [UILayerType.Popup]     = GetOrCreateLayer(PopupLayerName),
                [UILayerType.Top]       = GetOrCreateLayer(TopLayerName),
                [UILayerType.Guide]     = GetOrCreateLayer(GuideLayerName),
                [UILayerType.Loading]   = GetOrCreateLayer(LoadingLayerName),
                [UILayerType.UIPool]    = GetOrCreateLayer(PoolLayerName),
            };
            _layers[UILayerType.UIPool].gameObject.SetActive(false);
        }

        private RectTransform GetOrCreateLayer(string layerName)
        {
            if (_rootUiLayer.Find(layerName) is RectTransform layer)
                return layer;

            var layerObject = new GameObject(layerName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            layerObject.layer = _rootUiLayer.gameObject.layer;

            var rect = (RectTransform)layerObject.transform;
            rect.SetParent(_rootUiLayer, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public bool TryGetLayer(UILayerType layerType, out RectTransform layer)
        {
            layer = null;
            return _layers != null && _layers.TryGetValue(layerType, out layer) && layer != null;
        }

        public void Unbind()
        {
            _layers = null;
            _rootUiLayer = null;
        }
    }
}
