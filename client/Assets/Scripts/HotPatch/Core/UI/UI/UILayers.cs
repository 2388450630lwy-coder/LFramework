using System.Collections.Generic;
using Game.Logger;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Core
{
    public sealed class UILayers
    {
        private static UILayers _instance;

        public static UILayers Instance => _instance ??= new UILayers();

        internal static void ResetInstance()
        {
            _instance = null;
        }

        private RectTransform _rootUiLayer;
        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private Dictionary<UILayerType, RectTransform> _layers;

        public RectTransform RootUiLayer => _rootUiLayer;

        public Canvas Canvas => _canvas;

        public void BindUiRoot(GameObject uiRootInstance)
        {
            if (uiRootInstance == null)
            {
                GameLogger.LogError("UILayers.BindUiRoot failed, instance is null.", Channel.UI);
                return;
            }

            var rootRect = uiRootInstance.transform as RectTransform;
            if (rootRect == null)
            {
                GameLogger.LogError("UILayers.BindUiRoot failed, root is not RectTransform.", Channel.UI);
                return;
            }

            if (rootRect.localScale == Vector3.zero)
                rootRect.localScale = Vector3.one;

            _rootUiLayer = rootRect;
            _canvas = rootRect.GetComponent<Canvas>();
            _canvasScaler = rootRect.GetComponent<CanvasScaler>();

            RectTransform middleLayer = FindLayer("MiddleLayer", null);
            _layers = new Dictionary<UILayerType, RectTransform>
            {
                [UILayerType.Root] = _rootUiLayer,
                [UILayerType.Base] = FindLayer("BaseLayer", middleLayer),
                [UILayerType.Middle] = middleLayer,
                [UILayerType.Popup] = FindLayer("PopupLayer", middleLayer),
                [UILayerType.Top] = FindLayer("TopLayer", middleLayer),
                [UILayerType.Guide] = FindLayer("GuideLayer", middleLayer),
                [UILayerType.Loading] = FindLayer("LoadingLayer", middleLayer),
                [UILayerType.UIPool] = FindLayer("UIPoolLayer", middleLayer),
            };
        }

        public RectTransform GetLayer(UILayerType layerType)
        {
            if (_layers != null && _layers.TryGetValue(layerType, out RectTransform layer) && layer != null)
                return layer;

            return _rootUiLayer;
        }

        public void ResetEventSystem()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentInputModule == null)
                return;

            eventSystem.currentInputModule.DeactivateModule();
        }

        public void Unbind()
        {
            _layers = null;
            _rootUiLayer = null;
            _canvas = null;
            _canvasScaler = null;
        }

        private RectTransform FindLayer(string childName, RectTransform fallback)
        {
            if (_rootUiLayer.Find(childName) is RectTransform layer)
                return layer;

            GameLogger.LogWarning($"UILayers missing node {childName}, fallback to MiddleLayer.", Channel.UI);
            return fallback;
        }
    }
}
