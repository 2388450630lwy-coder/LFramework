using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using Game.GamePlay.UI;
using Game.Logger;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Channel = Game.Logger.Channel;
using Object = UnityEngine.Object;

namespace Game.Core
{
    /// <summary>
    /// 普通页面按请求顺序修改导航栈。Free 浮层独立开关，与栈内页面共享遮罩、输入和实例池。
    /// </summary>
    public sealed partial class UIManager : GameSingleObject<UIManager>
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        public const float DefaultAutoDestroyTime = 15f;
#else
        public const float DefaultAutoDestroyTime = 20f;
#endif

        private const string UiRootAddress = "UIRoot";
        private readonly UILayers _layers = new();
        private readonly Dictionary<string, UIModuleRegistration> _registrations = new();
        private GameObject _uiRootInstance;
        private ResourceComponent _resourceComponent;
        private InputAction _cancelAction;

        public bool IsReady { get; private set; }
        public RectTransform RootUiLayer => _layers.RootUiLayer;

        protected override void OnInit()
        {
            Load(null);
        }

        protected override void OnUpdate() { }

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
            ReleaseNavigation();

            CancelAllPoolTimers();
            foreach (IUIModule module in new List<IUIModule>(_instances.Keys))
                DisposeModule(module);

            _layers.Unbind();
            UIAssetLoader.ReleaseInstance(_uiRootInstance);
            _uiRootInstance = null;
        }

        public void Load(Action onComplete)
        {
            if (IsReady || !EnsureUiRoot())
            {
                onComplete?.Invoke();
                return;
            }

            _layers.BindUiRoot(_uiRootInstance);
            InitializeNavigation();
            var inputModule = _uiRootInstance.GetComponentInChildren<InputSystemUIInputModule>(true);
            _cancelAction = inputModule?.cancel?.action;
            if (_cancelAction != null)
                _cancelAction.performed += OnCancel;

            UIModuleRegistry.RegisterAll(this);
            IsReady = true;
            _resourceComponent = new ResourceComponent();
            _uiRootInstance.GetOrAddComponent<SpriteAtlasLoader>();
            onComplete?.Invoke();
        }

        public void RegisterModule<TModule>(string guiName, UILayerType layer,
            UIInstanceMode instanceMode = UIInstanceMode.Singleton, UINavigationMode navigationMode = UINavigationMode.Push,
            UICoverMode coverMode = UICoverMode.None) where TModule : IUIModule
        {
            var registration = new UIModuleRegistration(guiName, typeof(TModule), layer, instanceMode,
                navigationMode, coverMode);
            if (!_registrations.TryAdd(registration.GUIName, registration))
                GameLogger.LogWarning($"UIManager.RegisterModule duplicate registration. GUIName={registration.GUIName}", Channel.UI);
        }

        /// <summary>
        /// 默认沿用注册的导航模式。returnEntryId 指定返回目标，PopTo 模式下直接跳到该记录。
        /// </summary>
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

        public UniTask<IUIModule> OpenAsync<TData>(string guiName, TData data, UINavigationMode? mode = null,
            long? returnEntryId = null)
        {
            return NavigateAsync(guiName, mode, returnEntryId, typeof(IShowHandler<TData>),
                module => ((IShowHandler<TData>)module).OnShowData(data));
        }

        /// <summary>
        /// 请求返回。阻挡输入的 Free 浮层可以阻止返回，栈顶页面也可以优先处理返回操作。
        /// </summary>
        public void Back()
        {
            PopAsync().Forget();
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
            // 先锁定本次要关的浮层，避免排队期间误关后来打开的同名实例。
            FreeEntry freeEntry = FindFreeEntry(guiName);
            if (freeEntry?.Registration.IsSingleton == true)
                return await CloseFreeEntryAsync(freeEntry, shouldPlayExitAnim);

            bool hasClosedPage = await CloseNavigationAsync(entry => entry.Registration.GUIName == guiName,
                shouldPlayExitAnim, lastOnly: true);
            if (hasClosedPage)
                return true;

            if (_isNavigationReleased)
                return false;

            return await CloseFreeEntryAsync(freeEntry, shouldPlayExitAnim);
        }

        public UniTask<bool> CloseAsync(IUIModule module, bool shouldPlayExitAnim = true)
        {
            UINavigationEntry entry = FindNavigationEntry(module);
            if (entry != null)
                return CloseNavigationAsync(candidate => candidate == entry, shouldPlayExitAnim);

            FreeEntry freeEntry = _freeEntries.FindLast(overlay => overlay.Module == module);
            return CloseFreeEntryAsync(freeEntry, shouldPlayExitAnim);
        }

        /// <summary>
        /// 清空导航栈并取消已排队的打开请求。默认保留独立的 Free 浮层。
        /// </summary>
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
            // 清栈前还没显示的页面无需再加载或触发 OnShow。
            foreach (NavigationRequest pending in _navigationRequests)
            {
                if (pending.IsOpenRequest)
                    pending.IsCanceled = true;
            }

            return CloseAllMatchingAsync(_ => true, shouldIncludeFree);
        }

        public UniTask<bool> CloseAllAsync(string guiName)
        {
            FreeEntry freeEntry = FindFreeEntry(guiName);
            if (freeEntry?.Registration.IsSingleton == true)
                return CloseFreeEntryAsync(freeEntry, shouldPlayExitAnim: false);

            return CloseAllMatchingAsync(entry => entry.Registration.GUIName == guiName,
                shouldIncludeFree: freeEntry != null);
        }

        public bool TryGetLayer(UILayerType layer, out RectTransform rectTransform)
        {
            return _layers.TryGetLayer(layer, out rectTransform);
        }

        /// <summary>
        /// 查询栈内页面和 Free 浮层是否可见。挂起的页面仍在栈内，但此处返回 false。
        /// </summary>
        public bool IsShowing(string guiName)
        {
            if (_navigationEntries.Exists(entry => entry.Registration.GUIName == guiName && entry.Module.IsShown))
                return true;

            return _freeEntries.Exists(entry => entry.IsVisible && entry.Registration.GUIName == guiName
                && entry.Module.IsShown);
        }

        internal IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            foreach (UINavigationEntry entry in _orderedEntries)
                yield return entry.Module;
        }

        // Free 浮层独立开关。其他请求在执行时根据最新的栈计算导航方案。
        private async UniTask<IUIModule> NavigateAsync(string guiName, UINavigationMode? mode, long? returnEntryId,
            Type showHandlerType, Action<IUIModule> applyArgs)
        {
            // 返回上一页或按记录 ID 返回时，目标已在栈内，不需要通过界面名查注册表。
            bool isPopToEntry = mode == UINavigationMode.PopTo && returnEntryId.HasValue;
            bool needsRegistration = mode != UINavigationMode.Pop && !isPopToEntry;
            UIModuleRegistration registration = null;
            if (needsRegistration && !TryGetRegistration(guiName, showHandlerType, out registration))
                return null;

            UINavigationMode effectiveMode = mode ?? registration.NavigationMode;
            NavigationRequest request;
            switch (effectiveMode)
            {
                case UINavigationMode.Pop:
                    return await PopAsync();

                case UINavigationMode.Free:
                    return await OpenFreeAsync(registration, applyArgs);

                case UINavigationMode.PopTo:
                    request = new NavigationRequest(entries => UINavigationPlan.BuildPopTo(entries, guiName, returnEntryId),
                        refreshArgs: applyArgs);
                    break;

                default:
                    var candidate = new UINavigationEntry(++_lastEntryId, registration, returnEntryId, applyArgs);
                    request = new NavigationRequest(entries => UINavigationPlan.BuildOpen(entries, effectiveMode, candidate),
                        candidate: candidate, shouldPlayExitAnim: false);
                    break;
            }

            UINavigationPlan plan = await EnqueueNavigationAsync(request);
            return plan?.TopEntry?.Module;
        }

        private bool TryGetRegistration(string guiName, Type showHandlerType, out UIModuleRegistration registration)
        {
            registration = null;
            if (string.IsNullOrEmpty(guiName) || !_registrations.TryGetValue(guiName, out registration))
            {
                GameLogger.LogWarning($"UIManager module is not registered. GUIName={guiName}", Channel.UI);
                return false;
            }

            if (showHandlerType != null && !showHandlerType.IsAssignableFrom(registration.ModuleType))
            {
                GameLogger.LogWarning($"UIManager invalid args. GUIName={guiName}, Handler={showHandlerType}", Channel.UI);
                return false;
            }

            return true;
        }

        private async UniTask<bool> CloseAllMatchingAsync(Predicate<UINavigationEntry> matches, bool shouldIncludeFree)
        {
            UniTask<bool> closeStack = CloseNavigationAsync(matches, shouldPlayExitAnim: false);
            if (!shouldIncludeFree || _freeEntries.Count == 0)
                return await closeStack;

            var overlays = _freeEntries.FindAll(matches);
            var (hasClosedNavigation, hasClosedFree) = await UniTask.WhenAll(closeStack, CloseOverlaysAsync(overlays));
            return hasClosedNavigation || hasClosedFree;
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            if (InputManager.Instance?.IsActionBlocked(InputActionId.Cancel) == true
                || InputTextFocusDetector.IsTextInputFocused())
                return;

            Back();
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
    }
}
