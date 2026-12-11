using System;
using System.Collections.Generic;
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
        private GameObject _uiRootInstance;
        private ResourceComponent _resourceComponent;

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
            ReleaseNavigation();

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
            InitializeNavigation();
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

        public void RegisterModule<TModule>(string guiName, UILayerType layer, UIInstanceMode instanceMode = UIInstanceMode.Singleton,
            UINavigationMode navigationMode = UINavigationMode.Push, UICoverMode coverMode = UICoverMode.None) where TModule : IUIModule
        {
            var route = new UIRoute(guiName, typeof(TModule), layer, instanceMode, navigationMode, coverMode);
            if (!_routes.TryAdd(route.GUIName, route))
                GameLogger.LogWarning($"UIManager.RegisterModule duplicate route. Route={route.GUIName}", Channel.UI);
        }

        public void Open(string guiName, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            OpenAsync(guiName, mode, returnEntryId).Forget();
        }

        public void Open<TData>(string guiName, TData data, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            OpenAsync(guiName, data, mode, returnEntryId).Forget();
        }

        public UniTask<IUIModule> OpenAsync(string guiName, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            return NavigateAsync(guiName, mode, returnEntryId, null, null);
        }

        public UniTask<IUIModule> OpenAsync<TData>(string guiName, TData data, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            return NavigateAsync(guiName, data, mode, returnEntryId);
        }

        public void Close(string guiName, bool shouldPlayExitAnim = true)
        {
            CloseAsync(guiName, shouldPlayExitAnim).Forget();
        }

        public void Close(IUIModule module, bool shouldPlayExitAnim = true)
        {
            CloseAsync(module, shouldPlayExitAnim).Forget();
        }

        public async UniTask<bool> CloseAsync(string guiName, bool shouldPlayExitAnim = true)
        {
            if (await CloseNavigationByRouteAsync(guiName, shouldPlayExitAnim))
                return true;

            return await CloseFreeByRouteAsync(guiName, shouldPlayExitAnim);
        }

        public UniTask<bool> CloseAsync(IUIModule module, bool shouldPlayExitAnim = true)
        {
            UINavigationEntry entry = FindNavigationEntry(module);
            if (entry != null)
                return CloseNavigationEntryAsync(entry, shouldPlayExitAnim);

            UINavigationEntry freeEntry = _freeSlots.FindLast(slot => slot.Entry.Module == module)?.Entry;
            return CloseFreeEntryAsync(freeEntry, shouldPlayExitAnim);
        }

        public void CloseAll(bool shouldIncludeFree = false)
        {
            CloseAllAsync(shouldIncludeFree).Forget();
        }

        public void CloseAll(string guiName)
        {
            CloseAllAsync(guiName).Forget();
        }

        public async UniTask<bool> CloseAllAsync(bool shouldIncludeFree = false)
        {
            bool hasClosedNavigation = await CloseNavigationAllAsync();
            if (!shouldIncludeFree)
                return hasClosedNavigation;

            bool hasClosedFree = await CloseFreeAllAsync();
            return hasClosedNavigation || hasClosedFree;
        }

        public async UniTask<bool> CloseAllAsync(string guiName)
        {
            bool hasClosedNavigation = await CloseNavigationAllByRouteAsync(guiName);
            bool hasClosedFree = await CloseFreeAllByRouteAsync(guiName);
            return hasClosedNavigation || hasClosedFree;
        }

        public Action CreateCloseCallback(IUIModule module)
        {
            UINavigationEntry entry = FindNavigationEntry(module);
            if (entry != null)
            {
                return () => CloseNavigationEntryAsync(entry, shouldPlayExitAnim: true).Forget(exception =>
                    GameLogger.LogError($"UIManager.CreateCloseCallback failed. Route={entry.Route.GUIName}: {exception}",
                        Channel.UI));
            }

            UINavigationEntry freeEntry = _freeSlots.FindLast(slot => slot.Entry.Module == module)?.Entry;
            if (freeEntry != null)
            {
                return () => CloseFreeEntryAsync(freeEntry, shouldPlayExitAnim: true).Forget(exception =>
                    GameLogger.LogError($"UIManager.CreateCloseCallback failed. Route={freeEntry.Route.GUIName}: {exception}",
                        Channel.UI));
            }

            return null;
        }

        public bool IsShowing(string guiName)
        {
            return _navigationEntries.Exists(entry => entry.Route.GUIName == guiName && entry.Module.IsShown)
                || _freeSlots.Exists(slot => slot.IsVisible && slot.Entry.Route.GUIName == guiName && slot.Entry.Module.IsShown);
        }

        internal IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            foreach (UINavigationEntry entry in _navigationEntries)
            {
                if (entry.Module.IsShown)
                    yield return entry.Module;
            }

            foreach (UINavigationEntry entry in EnumerateVisibleFree())
                yield return entry.Module;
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
