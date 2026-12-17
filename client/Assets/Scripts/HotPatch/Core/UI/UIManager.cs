using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using Game.GamePlay.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Game.Core
{
    /// <summary>
    /// 普通页面按请求顺序修改导航栈。Free 浮层独立开关，与栈内页面共享遮罩、输入和实例池。
    /// </summary>
    public sealed class UIManager : GameSingleObject<UIManager>
    {
        private readonly UILayers _layers = new();
        private readonly UIModuleRegistry _registry = new();
        private readonly UIStack _stack = new();
        private readonly UIModulePool _pool;
        private readonly UIDisplay _display;
        private readonly UIOverlayManager _overlays;

        private UINavigator _navigator;
        private long _lastEntryId;
        private GameObject _uiRootInstance;
        private ResourceComponent _resourceComponent;
        private InputAction _cancelAction;

        public bool IsReady { get; private set; }
        public RectTransform RootUiLayer => _layers.RootUiLayer;

        public UIManager()
        {
            _display = new UIDisplay(_layers);
            _pool = new UIModulePool(_layers, _display);
            _overlays = new UIOverlayManager(_stack, _pool, _display);
            _navigator = new UINavigator(_stack, _pool, _display, _overlays);
        }

        protected override void OnInit()
        {
            Load(null);
        }

        protected override void OnUpdate() {}

        protected override void OnRelease()
        {
            IsReady = false;
            if (_cancelAction != null)
            {
                _cancelAction.performed -= OnCancel;
                _cancelAction = null;
            }

            _resourceComponent?.Dispose();
            _resourceComponent = null;
            _registry.Clear();
            _navigator.Release();
            _overlays.Clear();
            _display.Clear();
            _lastEntryId = 0;
            _pool.Clear();
            _layers.Unbind();
            UIAssetLoader.ReleaseInstance(_uiRootInstance);
            _uiRootInstance = null;
        }

        public void Load(Action onComplete)
        {
            if (!IsReady && _uiRootInstance == null)
                _uiRootInstance = UIAssetLoader.InstantiateRoot();

            if (IsReady || _uiRootInstance == null)
            {
                onComplete?.Invoke();
                return;
            }

            _layers.BindUiRoot(_uiRootInstance);
            if (_navigator.IsReleased)
                _navigator = new UINavigator(_stack, _pool, _display, _overlays);

            var inputModule = _uiRootInstance.GetComponentInChildren<InputSystemUIInputModule>(true);
            _cancelAction = inputModule?.cancel?.action;
            if (_cancelAction != null)
                _cancelAction.performed += OnCancel;

            _registry.RegisterAll();
            IsReady = true;
            _resourceComponent = new ResourceComponent();
            _uiRootInstance.GetOrAddComponent<SpriteAtlasLoader>();
            onComplete?.Invoke();
        }

        /// <summary>
        /// 默认沿用注册的导航模式。returnEntryId 指定返回目标，PopTo 模式下直接跳到该记录。
        /// </summary>
        public void Open(string guiName, IUIData data = null, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            OpenAsync(guiName, data, mode, returnEntryId).Forget();
        }

        public void Open(string guiName, UINavigationMode navigationMode, long? returnEntryId = null)
        {
            Open(guiName, null, navigationMode, returnEntryId);
        }

        public UniTask<IUIModule> OpenAsync(string guiName, IUIData data = null, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            // 这两种操作直接查栈，调用方可以不传页面名。
            if (mode == UINavigationMode.Pop)
                return _navigator.BackAsync();

            if (mode == UINavigationMode.PopTo && returnEntryId.HasValue)
                return _navigator.PopToAsync(guiName, returnEntryId, data);

            var registration = _registry.Get(guiName);
            if (registration == null)
                return UniTask.FromResult<IUIModule>(null);

            var effectiveMode = mode ?? registration.NavigationMode;
            switch (effectiveMode)
            {
                case UINavigationMode.Pop:
                    return _navigator.BackAsync();
                case UINavigationMode.PopTo:
                    return _navigator.PopToAsync(guiName, returnEntryId, data);
                case UINavigationMode.Free:
                    return _overlays.OpenAsync(new UIEntry(++_lastEntryId, registration), data);
                default:
                    var entry = new UIEntry(++_lastEntryId, registration, returnEntryId);
                    return _navigator.OpenAsync(entry, effectiveMode, data);
            }
        }

        public UniTask<IUIModule> OpenAsync(string guiName, UINavigationMode navigationMode, long? returnEntryId = null)
        {
            return OpenAsync(guiName, null, navigationMode, returnEntryId);
        }

        /// <summary>
        /// 按名称只关闭一个页面。同名多实例优先关闭栈中最后一个，指定实例请用 Close(IUIModule)。
        /// </summary>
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
            // 提前锁定浮层，避免误关排队期间新开的同名实例。
            var overlay = _overlays.Find(guiName);
            if (overlay != null
                && (overlay.Entry.Registration.IsSingleton || !_navigator.HasPageOrPendingOpen(guiName)))
                return await _overlays.CloseAsync(overlay, shouldPlayExitAnim);

            if (await _navigator.CloseAsync(guiName, null, shouldPlayExitAnim))
                return true;

            return await _overlays.CloseAsync(overlay, shouldPlayExitAnim);
        }

        public UniTask<bool> CloseAsync(IUIModule module, bool shouldPlayExitAnim = true)
        {
            var entry = _navigator.Find(module);
            if (entry == null)
                return _overlays.CloseAsync(_overlays.Find(module), shouldPlayExitAnim);
                
            return _navigator.CloseAsync(null, entry.Id, shouldPlayExitAnim);
        }

        public void CloseAll(bool shouldIncludeFree = false)
        {
            CloseAllAsync(shouldIncludeFree).Forget();
        }

        public void CloseAll(string guiName)
        {
            CloseAllAsync(guiName).Forget();
        }

        public UniTask<bool> CloseAllAsync(bool shouldIncludeFree = false)
        {
            return CloseMatchingAsync(null, shouldIncludeFree);
        }

        public UniTask<bool> CloseAllAsync(string guiName)
        {
            if (string.IsNullOrEmpty(guiName))
                return UniTask.FromResult(false);

            var overlay = _overlays.Find(guiName);
            if (overlay?.Entry.Registration.IsSingleton == true)
                return _overlays.CloseAsync(overlay, false);

            if (overlay != null && !_navigator.HasPageOrPendingOpen(guiName))
                return _overlays.CloseAllAsync(guiName);

            return CloseMatchingAsync(guiName, overlay != null);
        }

        public void Back()
        {
            _navigator.BackAsync().Forget();
        }

        public bool TryGetLayer(UILayerType layer, out RectTransform rectTransform)
        {
            return _layers.TryGetLayer(layer, out rectTransform);
        }

        public bool IsShowing(string guiName)
        {
            return _navigator.IsShowing(guiName) || _overlays.IsShowing(guiName);
        }

        internal IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            return _display.EnumerateVisibleModules();
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            var isBlocked = InputManager.Instance.IsActionBlocked(InputActionId.Cancel);
            var isTextInputFocused = InputTextFocusDetector.IsTextInputFocused();
            if (isBlocked || isTextInputFocused)
                return;

            Back();
        }

        private async UniTask<bool> CloseMatchingAsync(string guiName, bool shouldIncludeFree)
        {
            var pages = _navigator.CloseAllAsync(guiName);
            if (!shouldIncludeFree || _overlays.Entries.Count == 0)
                return await pages;

            var (closedPages, closedOverlays) = await UniTask.WhenAll(pages, _overlays.CloseAllAsync(guiName));
            return closedPages || closedOverlays;
        }
    }
}
