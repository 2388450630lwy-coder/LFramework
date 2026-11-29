using System;
using System.Collections.Generic;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.GamePlay.UI;
using Game.Logger;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Core
{
    public sealed partial class UIManager : GameSingleObject<UIManager>
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        public const float DefaultAutoDestroyTime = 15f;
#else
        public const float DefaultAutoDestroyTime = 20f;
#endif

        private const string UiRootAddress = "UIRoot";

        private readonly struct ModuleRegistration
        {
            public Type ModuleType { get; }
            public UILayerType Layer { get; }

            public ModuleRegistration(Type moduleType, UILayerType layer)
            {
                ModuleType = moduleType;
                Layer = layer;
            }
        }

        private readonly UILayers _layers = new();
        private readonly Dictionary<string, ModuleRegistration> _registrations = new();

        private GameObject _uiRootInstance;
        private ResourceComponent _resourceComponent;
        private bool _isReady;

        public bool IsReady => _isReady;

        public RectTransform RootUiLayer => _layers.RootUiLayer;

        protected override void OnInit()
        {
            Load(null);
        }

        protected override void OnUpdate()
        {
        }

        public void Load(Action onComplete)
        {
            if (_isReady)
            {
                onComplete?.Invoke();
                return;
            }

            if (!EnsureUiRoot())
            {
                GameLogger.LogError("UIManager.Load failed, UI root could not be created.", Channel.UI);
                onComplete?.Invoke();
                return;
            }

            _layers.BindUiRoot(_uiRootInstance);
            UIModuleRegistry.RegisterAll(this);
            _resourceComponent = new ResourceComponent();
            _uiRootInstance.GetOrAddComponent<SpriteAtlasLoader>();
            _isReady = true;
            onComplete?.Invoke();
        }

        protected override void OnRelease()
        {
            _resourceComponent?.Dispose();
            _resourceComponent = null;
            CancelAllPoolTimers();
            DisposeAllModules();
            _registrations.Clear();
            _layers.Unbind();

            if (_uiRootInstance != null)
            {
                if (ResourceManager.Instance != null)
                    ResourceManager.Instance.ReleaseInstance(_uiRootInstance);
                else
                    Object.Destroy(_uiRootInstance);

                _uiRootInstance = null;
            }

            _isReady = false;
        }

        public void RegisterModule(string moduleKey, Type moduleType, UILayerType layer = UILayerType.Middle)
        {
            if (!_registrations.TryAdd(moduleKey, new ModuleRegistration(moduleType, layer)))
                GameLogger.LogWarning($"UIManager.RegisterModule duplicate key, ignored. Key={moduleKey}", Channel.UI);
        }

        public bool IsModuleRegistered(string moduleKey)
        {
            return _registrations.ContainsKey(moduleKey);
        }

        public IUIModule Open(string moduleKey, bool isClearActivates = false)
        {
            IUIModule module = OpenStack(moduleKey, isClearActivates);
            module?.Show();
            return module;
        }

        public IUIModule Open<TData>(string moduleKey, TData data, bool isClearActivates = false)
        {
            IUIModule module = OpenStack(moduleKey, isClearActivates);
            module?.Show(data);
            return module;
        }

        public IUIModule OpenAbove(string moduleKey, UILayerType? layer = null)
        {
            IUIModule module = OpenAboveStack(moduleKey, layer);
            module?.Show();
            return module;
        }

        public IUIModule OpenAbove<TData>(string moduleKey, TData data, UILayerType? layer = null)
        {
            IUIModule module = OpenAboveStack(moduleKey, layer);
            module?.Show(data);
            return module;
        }

        public IUIModule OpenFree(string moduleKey, UILayerType layer = UILayerType.Popup)
        {
            IUIModule module = OpenFreeModule(moduleKey, layer);
            module?.Show();
            return module;
        }

        public IUIModule OpenFree<TData>(string moduleKey, TData data, UILayerType layer = UILayerType.Popup)
        {
            IUIModule module = OpenFreeModule(moduleKey, layer);
            module?.Show(data);
            return module;
        }

        public bool IsShowing(string moduleKey)
        {
            return _stackModules.TryGetValue(moduleKey, out IUIModule module) && module.IsShow;
        }

        public bool IsFreeShowing(string moduleKey)
        {
            return _freeModules.TryGetValue(moduleKey, out IUIModule module) && module.IsShow;
        }

        public RectTransform GetLayer(UILayerType layer)
        {
            return _layers.GetLayer(layer);
        }

        internal IEnumerable<IUIModule> EnumerateModules()
        {
            foreach (IUIModule module in _activeStack)
                yield return module;

            foreach (IUIModule module in _freeModules.Values)
                yield return module;
        }

        private bool EnsureUiRoot()
        {
            if (_uiRootInstance != null)
                return true;

            if (ResourceManager.Instance == null)
            {
                GameLogger.LogError("UIManager failed to create UI root, ResourceManager is not ready.", Channel.UI);
                return false;
            }

            _uiRootInstance = ResourceManager.Instance.InstantiateSync(UiRootAddress);
            if (_uiRootInstance == null)
            {
                GameLogger.LogError($"UIManager failed to instantiate UI root. Location={UiRootAddress}", Channel.UI);
                return false;
            }

            _uiRootInstance.name = UiRootAddress;
            Object.DontDestroyOnLoad(_uiRootInstance);
            return true;
        }
    }
}
