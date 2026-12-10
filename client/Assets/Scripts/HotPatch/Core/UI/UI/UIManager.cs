using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using Game.GamePlay.UI;
using Game.Logger;
using UnityEngine;
using Channel = Game.Logger.Channel;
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

        private readonly UILayers _layers = new();
        private readonly Dictionary<IUIModule, string> _moduleRoutes = new();
        private readonly HashSet<string> _reservedSingletonRoutes = new();

        private GameObject _uiRootInstance;
        private ResourceComponent _resourceComponent;
        private UIRouter _router;

        public bool IsReady { get; private set; }
        public RectTransform RootUiLayer => _layers.RootUiLayer;

        protected override void OnInit()
        {
            Load(null);
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            IsReady = false;
            _resourceComponent?.Dispose();
            _resourceComponent = null;
            _router?.Release();
            _router = null;

            CancelAllPoolTimers();
            foreach (IUIModule module in new List<IUIModule>(_moduleRoutes.Keys))
                DisposeModule(module);

            _pooledModules.Clear();
            _reservedSingletonRoutes.Clear();
            _layers.Unbind();
            ReleaseUiRoot();
        }

        public void Load(Action onComplete)
        {
            if (IsReady)
            {
                onComplete?.Invoke();
                return;
            }

            if (!EnsureUiRoot())
            {
                onComplete?.Invoke();
                return;
            }

            _layers.BindUiRoot(_uiRootInstance);
            _router = new UIRouter();
            UIModuleRegistry.RegisterAll(this);
            IsReady = true;
            _resourceComponent = new ResourceComponent();
            _uiRootInstance.GetOrAddComponent<SpriteAtlasLoader>();
            onComplete?.Invoke();
        }

        public RectTransform GetLayer(UILayerType layer)
        {
            return _layers.GetLayer(layer);
        }

        internal IUIModule Reserve(UIRoute route)
        {
            bool isSingleton = route.InstanceMode == UIInstanceMode.Singleton;
            if (isSingleton && !_reservedSingletonRoutes.Add(route.Id))
            {
                GameLogger.LogWarning($"UIManager.Reserve singleton already in use. Route={route.Id}", Channel.UI);
                return null;
            }

            IUIModule module = null;
            bool isFromPool = false;
            bool isAccepted = false;
            try
            {
                // 先探测再在 TryEnter 通过后移出池，避免进入失败时重新入池并重置定时器。
                isFromPool = TryPeekPooledModule(route.Id, canReuseExitingModule: isSingleton, out module);
                if (!isFromPool)
                {
                    module = (IUIModule)Activator.CreateInstance(route.ModuleType, route.Id);
                    _moduleRoutes.Add(module, route.Id);
                }

                if (!module.TryEnter())
                    return null;

                if (isFromPool)
                    CommitTakeFromPool(module);

                isAccepted = true;
                return module;
            }
            finally
            {
                if (!isAccepted && isSingleton)
                    _reservedSingletonRoutes.Remove(route.Id);

                if (!isAccepted && !isFromPool && module != null)
                    DisposeModule(module);
            }
        }

        internal UniTask<bool> PrepareAsync(UINavigationEntry entry, CancellationToken cancellationToken)
        {
            return entry.Module.PrepareAsync(_layers.GetLayer(UILayerType.UIPool), cancellationToken);
        }

        internal void OpenView(UINavigationEntry entry)
        {
            entry.Module.SetParent(_layers.GetLayer(entry.Route.Layer));
            entry.Module.OpenView(entry.ApplyArgs);
        }

        internal void CloseView(UINavigationEntry entry, bool shouldPlayExitAnim)
        {
            entry.Module.CloseView(shouldPlayExitAnim);
            ReleaseSingletonReservation(entry);
            RecycleToPool(entry.Module);
        }

        internal void Discard(UINavigationEntry entry)
        {
            ReleaseSingletonReservation(entry);
            DisposeModule(entry.Module);
        }

        private void ReleaseSingletonReservation(UINavigationEntry entry)
        {
            if (entry.Route.InstanceMode == UIInstanceMode.Singleton && _moduleRoutes.ContainsKey(entry.Module))
                _reservedSingletonRoutes.Remove(entry.Route.Id);
        }

        private void DisposeModule(IUIModule module)
        {
            if (!_moduleRoutes.Remove(module, out string routeId) || module.IsDestroyed)
                return;

            try
            {
                module.Dispose();
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIManager.DisposeModule failed. Route={routeId}: {exception}", Channel.UI);
            }
        }

        private bool EnsureUiRoot()
        {
            if (_uiRootInstance != null)
                return true;

            _uiRootInstance = ResourceManager.Instance?.InstantiateSync(UiRootAddress);
            if (_uiRootInstance == null)
            {
                GameLogger.LogError($"UIManager could not instantiate {UiRootAddress}.", Channel.UI);
                return false;
            }

            _uiRootInstance.name = UiRootAddress;
            Object.DontDestroyOnLoad(_uiRootInstance);
            return true;
        }

        private void ReleaseUiRoot()
        {
            if (_uiRootInstance == null)
                return;

            if (ResourceManager.Instance != null)
                ResourceManager.Instance.ReleaseInstance(_uiRootInstance);
            else
                Object.Destroy(_uiRootInstance);

            _uiRootInstance = null;
        }
    }
}
