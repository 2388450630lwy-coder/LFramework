using System.Collections.Generic;
using Game.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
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

            if (rootRect.localScale == Vector3.zero)
                rootRect.localScale = Vector3.one;

            _rootUiLayer = rootRect;

            RectTransform middleLayer = FindLayer(MiddleLayerName, fallback: null);
            RectTransform poolLayer = _rootUiLayer.Find(PoolLayerName) as RectTransform ?? CreateLayer(PoolLayerName);
            poolLayer.gameObject.SetActive(false);

            _layers = new Dictionary<UILayerType, RectTransform>
            {
                [UILayerType.Root] = _rootUiLayer,
                [UILayerType.Base] = FindLayer(BaseLayerName, middleLayer),
                [UILayerType.Middle] = middleLayer,
                [UILayerType.Popup] = FindLayer(PopupLayerName, middleLayer),
                [UILayerType.Top] = FindLayer(TopLayerName, middleLayer),
                [UILayerType.Guide] = FindLayer(GuideLayerName, middleLayer),
                [UILayerType.Loading] = FindLayer(LoadingLayerName, middleLayer),
                [UILayerType.UIPool] = poolLayer,
            };
        }

        public RectTransform GetLayer(UILayerType layerType)
        {
            if (_layers != null && _layers.TryGetValue(layerType, out RectTransform layer) && layer != null)
                return layer;

            return _rootUiLayer;
        }

        public void Unbind()
        {
            _layers = null;
            _rootUiLayer = null;
        }

        private RectTransform FindLayer(string childName, RectTransform fallback)
        {
            if (_rootUiLayer.Find(childName) is RectTransform layer)
                return layer;

            string fallbackHint = fallback != null ? $"fallback to {fallback.name}" : "no fallback available";
            GameLogger.LogWarning($"UILayers missing node {childName}, {fallbackHint}.", Channel.UI);
            return fallback;
        }

        private RectTransform CreateLayer(string layerName)
        {
            var layer = new GameObject(layerName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            layer.layer = _rootUiLayer.gameObject.layer;

            var rect = (RectTransform)layer.transform;
            rect.SetParent(_rootUiLayer, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
