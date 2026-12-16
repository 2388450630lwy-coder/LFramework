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
        private Dictionary<UILayerType, RectTransform> _layers;

        public RectTransform RootUiLayer { get; private set; }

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
            RootUiLayer = rootRect;

            _layers = new Dictionary<UILayerType, RectTransform>
            {
                [UILayerType.Root]      = RootUiLayer,
                [UILayerType.Base]      = GetOrCreateLayer("BaseLayer"),
                [UILayerType.Middle]    = GetOrCreateLayer("MiddleLayer"),
                [UILayerType.Popup]     = GetOrCreateLayer("PopupLayer"),
                [UILayerType.Top]       = GetOrCreateLayer("TopLayer"),
                [UILayerType.Guide]     = GetOrCreateLayer("GuideLayer"),
                [UILayerType.Loading]   = GetOrCreateLayer("LoadingLayer"),
                [UILayerType.UIPool]    = GetOrCreateLayer("UIPoolLayer"),
            };
            _layers[UILayerType.UIPool].gameObject.SetActive(false);
        }

        private RectTransform GetOrCreateLayer(string layerName)
        {
            if (RootUiLayer.Find(layerName) is RectTransform layer)
                return layer;

            var layerObject = new GameObject(layerName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            layerObject.layer = RootUiLayer.gameObject.layer;

            var rect = (RectTransform)layerObject.transform;
            rect.SetParent(RootUiLayer, false);
            rect.StretchFullScreen();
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
            RootUiLayer = null;
        }
    }
}
