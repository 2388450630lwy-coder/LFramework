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
            public UIInstanceMode InstanceMode { get; }

            public ModuleRegistration(Type moduleType, UILayerType layer, UIInstanceMode instanceMode)
            {
                ModuleType = moduleType;
                Layer = layer;
                InstanceMode = instanceMode;
            }
        }

        private readonly UILayers _layers = new();
        private readonly Dictionary<string, ModuleRegistration> _registrations = new();
        private readonly Dictionary<IUIModule, Action> _closeCallbacks = new();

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

        public void RegisterModule(string moduleKey, Type moduleType, UILayerType layer = UILayerType.Middle,
            UIInstanceMode instanceMode = UIInstanceMode.Singleton)
        {
            if (!_registrations.TryAdd(moduleKey, new ModuleRegistration(moduleType, layer, instanceMode)))
                GameLogger.LogWarning($"UIManager.RegisterModule duplicate key, ignored. Key={moduleKey}", Channel.UI);
        }

        public bool IsModuleRegistered(string moduleKey)
        {
            return _registrations.ContainsKey(moduleKey);
        }

        public IUIModule Open(string moduleKey, OpenOption option = OpenOption.Cover)
        {
            IUIModule module = OpenStack(moduleKey, option);
            module?.Show();
            return module;
        }

        public IUIModule Open<TData>(string moduleKey, TData data, OpenOption option = OpenOption.Cover)
        {
            IUIModule module = OpenStack(moduleKey, option);
            module?.Show(data);
            return module;
        }

        // 保留 error 级旧签名，防止 Open(key, true) 静默匹配到 Open<bool>。
        [Obsolete("Use Open(string, OpenOption) instead.", error: true)]
        public IUIModule Open(string moduleKey, bool isClearActivates)
        {
            return Open(moduleKey, isClearActivates ? OpenOption.ClearStack : OpenOption.Cover);
        }

        public IUIModule OpenAbove(string moduleKey)
        {
            IUIModule module = OpenOverlay(_activeStack, moduleKey, nameof(OpenAbove));
            module?.Show();
            return module;
        }

        public IUIModule OpenAbove<TData>(string moduleKey, TData data)
        {
            IUIModule module = OpenOverlay(_activeStack, moduleKey, nameof(OpenAbove));
            module?.Show(data);
            return module;
        }

        public IUIModule OpenFree(string moduleKey)
        {
            IUIModule module = OpenOverlay(_activeFreeModules, moduleKey, nameof(OpenFree));
            module?.Show();
            return module;
        }

        public IUIModule OpenFree<TData>(string moduleKey, TData data)
        {
            IUIModule module = OpenOverlay(_activeFreeModules, moduleKey, nameof(OpenFree));
            module?.Show(data);
            return module;
        }

        public void Close(string moduleKey)
        {
            IUIModule module = FindLastActiveModule(_activeStack, moduleKey);
            if (module == null)
            {
                GameLogger.LogWarning($"UIManager.Close failed, module not open. Key={moduleKey}", Channel.UI);
                return;
            }

            CloseStackModule(module);
        }

        /// <summary>关闭当前活跃的模块对象。延迟关闭请使用 CreateCloseCallback。</summary>
        public void Close(IUIModule module)
        {
            if (module == null)
                return;

            if (!CloseStackModule(module))
                CloseFreeModule(module);
        }

        /// <summary>为当前活跃周期创建关闭回调。模块关闭后，即使对象被池复用，旧回调也会失效。</summary>
        public Action CreateCloseCallback(IUIModule module)
        {
            if (module == null || module.IsDestroy
                || (!_activeStack.Contains(module) && !_activeFreeModules.Contains(module)))
                return null;

            if (_closeCallbacks.TryGetValue(module, out Action existing))
                return existing;

            Action callback = null;
            callback = () =>
            {
                if (_closeCallbacks.TryGetValue(module, out Action current) && ReferenceEquals(current, callback))
                    Close(module);
            };
            _closeCallbacks.Add(module, callback);
            return callback;
        }

        public void CloseFree(string moduleKey)
        {
            IUIModule module = FindLastActiveModule(_activeFreeModules, moduleKey);
            if (module != null)
                CloseFreeModule(module);
        }

        public void CloseAll()
        {
            HideActiveStack(clearStack: true);
        }

        public void CloseAll(string moduleKey)
        {
            CloseAllStackModules(moduleKey);
            CloseAllFreeModules(moduleKey);
        }

        public bool IsShowing(string moduleKey)
        {
            return HasShowingModule(_activeStack, moduleKey);
        }

        public bool IsFreeShowing(string moduleKey)
        {
            return HasShowingModule(_activeFreeModules, moduleKey);
        }

        public RectTransform GetLayer(UILayerType layer)
        {
            return _layers.GetLayer(layer);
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
