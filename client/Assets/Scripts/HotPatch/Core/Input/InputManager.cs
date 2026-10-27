using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core
{
    public sealed class InputManager : GameSingleObject<InputManager>
    {
        private const int DefaultContextPriority = 0;

        private InputActionRegistry _registry;
        private InputContextStack _contextStack;
        private InputActionStateTracker _stateTracker;
        private InputBlockerRegistry _blockerRegistry;
        private InputDeviceDetector _deviceDetector;
        private InputBuffer _inputBuffer;
        private MobileControlHUDController _mobileHud;
        private InputActionCallbackBinder _callbackBinder;
        private InputActionHandlerRegistry _handlerRegistry;

        private InputStateSnapshot _cachedSnapshot;
        private InputDeviceType _previousDevice = InputDeviceType.Unknown;
        private ControlSchemeId _previousScheme = ControlSchemeId.KeyboardMouse;
        private GamepadBrand _previousGamepadBrand = GamepadBrand.Unknown;

        private bool _isGlobalInputEnabled = true;
        private int _textInputBlockerId;

        public bool IsGlobalInputEnabled
        {
            get { return _isGlobalInputEnabled; }
        }

        public InputDeviceType ActiveDevice
        {
            get
            {
                if (_deviceDetector == null)
                    return InputDeviceType.Unknown;

                return _deviceDetector.ActiveDevice;
            }
        }

        public GamepadBrand ActiveGamepadBrand
        {
            get
            {
                if (_deviceDetector == null)
                    return GamepadBrand.Unknown;

                return _deviceDetector.ActiveGamepadBrand;
            }
        }

        public ControlSchemeId ActiveControlScheme
        {
            get
            {
                if (_deviceDetector == null)
                    return ControlSchemeId.KeyboardMouse;

                return _deviceDetector.ActiveScheme;
            }
        }

        public bool IsGamepadConnected
        {
            get { return _deviceDetector != null && _deviceDetector.IsGamepadConnected; }
        }

        public bool IsMobileControlUIVisible
        {
            get { return _mobileHud != null && _mobileHud.IsVisible; }
        }

        protected override void OnInit()
        {
        }

        public void Load(Action onComplete)
        {
            if (_registry != null)
            {
                onComplete?.Invoke();
                return;
            }

            InputActionAsset asset = InputActionAssetLoader.Load();
            if (asset == null)
            {
                GameLogger.LogError("InputManager.Load failed, InputActionAsset is null.");
                onComplete?.Invoke();
                return;
            }

            _registry = new InputActionRegistry();
            _registry.Initialize(asset);
            _blockerRegistry = new InputBlockerRegistry();
            _stateTracker = new InputActionStateTracker();
            _deviceDetector = new InputDeviceDetector();
            _inputBuffer = new InputBuffer();
            _mobileHud = new MobileControlHUDController();
            _handlerRegistry = new InputActionHandlerRegistry();
            _contextStack = new InputContextStack(_registry);
            _callbackBinder = new InputActionCallbackBinder(_registry, DispatchAction);

            PlatformInputDefaults platformDefaults = InputPlatformInitializer.GetDefaults();
            _deviceDetector.Initialize();
            _deviceDetector.IsAutoSchemeEnabled = true;
            SetControlScheme(platformDefaults.DefaultScheme);
            _mobileHud.SetVisible(platformDefaults.ShowMobileHud);

            _contextStack.Push(InputContextId.Gameplay, DefaultContextPriority);
            _callbackBinder.BindAll();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _contextStack.Push(InputContextId.Debug, DefaultContextPriority);
#endif

            _cachedSnapshot = BuildSnapshot();
            onComplete?.Invoke();
        }

        protected override void OnUpdate()
        {
            if (_registry == null)
                return;

            UpdateTextInputBlocker();
            _deviceDetector.Update();
            ApplyControlSchemeIfNeeded();
            BroadcastDeviceChangedIfNeeded();

            bool canPollInput = _isGlobalInputEnabled || HasCutsceneSkipEnabled();
            _stateTracker.Update(_registry, _blockerRegistry, canPollInput);
            RecordInputBuffer();
            _cachedSnapshot = BuildSnapshot();
            UpdateMobileControlVisibility();
        }

        protected override void OnRelease()
        {
            _callbackBinder?.UnbindAll();
            _handlerRegistry?.Clear();

            if (_textInputBlockerId != 0)
            {
                _blockerRegistry?.Pop(_textInputBlockerId);
                _textInputBlockerId = 0;
            }

            _contextStack?.Clear();
            _blockerRegistry?.Clear();
            _inputBuffer?.Clear();
            _mobileHud?.Release();
            _deviceDetector?.Release();
            _registry?.Dispose();

            _callbackBinder = null;
            _handlerRegistry = null;
            _contextStack = null;
            _blockerRegistry = null;
            _stateTracker = null;
            _deviceDetector = null;
            _inputBuffer = null;
            _mobileHud = null;
            _registry = null;
        }

        public override void OnApplicationFocus(bool focus)
        {
            if (!focus)
                _stateTracker?.ResetAll();
        }

        public Vector2 GetVector2(InputActionId actionId)
        {
            if (!CanQueryAction(actionId))
                return Vector2.zero;

            return _stateTracker.GetVector2(actionId);
        }

        public float GetAxis1D(InputActionId actionId)
        {
            if (!CanQueryAction(actionId))
                return 0f;

            return _stateTracker.GetScalar(actionId);
        }

        public bool IsPressed(InputActionId actionId)
        {
            if (!CanQueryAction(actionId))
                return false;

            return _stateTracker.IsPressed(actionId);
        }

        public bool WasPressedThisFrame(InputActionId actionId)
        {
            if (!CanQueryAction(actionId))
                return false;

            return _stateTracker.WasPressedThisFrame(actionId);
        }

        public bool WasReleasedThisFrame(InputActionId actionId)
        {
            if (!CanQueryAction(actionId))
                return false;

            return _stateTracker.WasReleasedThisFrame(actionId);
        }

        public float GetHoldDuration(InputActionId actionId)
        {
            if (!CanQueryAction(actionId))
                return 0f;

            return _stateTracker.GetHoldDuration(actionId);
        }

        public InputStateSnapshot GetSnapshot()
        {
            return _cachedSnapshot;
        }

        public void ConsumeAction(InputActionId actionId)
        {
            if (_stateTracker == null)
                return;

            _stateTracker.Consume(actionId);
        }

        public bool IsActionBlocked(InputActionId actionId)
        {
            if (!_isGlobalInputEnabled && !IsCutsceneAction(actionId))
                return true;

            return _blockerRegistry != null && _blockerRegistry.IsBlocked(actionId);
        }

        public void SetGlobalInputEnabled(bool enabled)
        {
            _isGlobalInputEnabled = enabled;
            if (!enabled)
                _stateTracker?.ResetAll();
        }

        public void PushContext(InputContextId contextId, int priority = DefaultContextPriority)
        {
            if (!TryGetContextStack(out InputContextStack contextStack, nameof(PushContext)))
                return;

            InputContextId previous = contextStack.TopContext;
            if (!contextStack.Push(contextId, priority))
                return;

            BroadcastContextChanged(previous, contextStack.TopContext);
        }

        public void PopContext(InputContextId contextId)
        {
            if (!TryGetContextStack(out InputContextStack contextStack, nameof(PopContext)))
                return;

            InputContextId previous = contextStack.TopContext;
            if (!contextStack.Pop(contextId))
                return;

            BroadcastContextChanged(previous, contextStack.TopContext);
        }

        public void ReplaceTopContext(InputContextId contextId)
        {
            if (!TryGetContextStack(out InputContextStack contextStack, nameof(ReplaceTopContext)))
                return;

            InputContextId previous = contextStack.TopContext;
            if (!contextStack.ReplaceTop(contextId))
                return;

            BroadcastContextChanged(previous, contextStack.TopContext);
        }

        public InputContextId GetTopContext()
        {
            if (_contextStack == null)
                return InputContextId.None;

            return _contextStack.TopContext;
        }

        public IReadOnlyList<InputContextId> GetContextStackSnapshot()
        {
            if (_contextStack == null)
                return Array.Empty<InputContextId>();

            return _contextStack.GetSnapshot();
        }

        public int PushBlocker(object owner, InputBlockMask mask, string reason = null)
        {
            if (_blockerRegistry == null)
            {
                GameLogger.LogError("InputManager.PushBlocker failed, manager is not initialized.");
                return 0;
            }

            return _blockerRegistry.Push(owner, mask, reason);
        }

        public void PopBlocker(int blockerId)
        {
            _blockerRegistry?.Pop(blockerId);
        }

        public void PopBlockerByOwner(object owner)
        {
            _blockerRegistry?.PopByOwner(owner);
        }

        public void SetControlScheme(ControlSchemeId scheme)
        {
            if (_deviceDetector == null || _registry == null || _registry.Asset == null)
                return;

            _deviceDetector.TryApplyScheme(_registry.Asset, scheme);
        }

        public void SetControlSchemeAuto(bool enabled)
        {
            if (_deviceDetector == null)
                return;

            _deviceDetector.IsAutoSchemeEnabled = enabled;
        }

        public void ApplyPlatformDefaults()
        {
            PlatformInputDefaults platformDefaults = InputPlatformInitializer.GetDefaults();
            SetControlSchemeAuto(true);
            SetControlScheme(platformDefaults.DefaultScheme);
            _mobileHud?.SetVisible(platformDefaults.ShowMobileHud);
        }

        public void SetMobileControlUIVisible(bool visible)
        {
            _mobileHud?.SetVisible(visible);
        }

        public string GetPromptIconPath(InputActionId actionId)
        {
            return InputPromptResolver.ResolveIconPath(actionId, ActiveControlScheme, ActiveGamepadBrand);
        }

        public string GetPromptDisplayText(InputActionId actionId)
        {
            return InputPromptResolver.ResolveDisplayText(actionId, ActiveControlScheme, ActiveGamepadBrand);
        }

        public void RegisterAction(object owner, InputActionId actionId, Action<InputActionTriggeredEvent> handler, int priority = 0)
        {
            if (_handlerRegistry == null)
            {
                GameLogger.LogError("InputManager.RegisterAction failed, manager is not initialized.");
                return;
            }

            _handlerRegistry.Register(owner, actionId, handler, priority);
        }

        public void UnregisterAction(object owner)
        {
            _handlerRegistry?.UnregisterOwner(owner);
        }

        public bool MatchInputSequence(IReadOnlyList<InputActionId> pattern)
        {
            if (_inputBuffer == null)
                return false;

            return _inputBuffer.MatchSequence(pattern, Time.frameCount);
        }

        public void ClearInputBuffer()
        {
            _inputBuffer?.Clear();
        }

        private void DispatchAction(InputActionId actionId, InputPhase phase, InputAction.CallbackContext context)
        {
            if (IsActionBlocked(actionId))
                return;

            InputActionValueReader.ReadContextValues(context, out Vector2 vector2Value, out float scalarValue);
            InputActionTriggeredEvent eventData = new InputActionTriggeredEvent(
                actionId, phase, vector2Value, scalarValue, ActiveDevice, ActiveControlScheme);

            _handlerRegistry?.Dispatch(eventData);
        }

        private InputStateSnapshot BuildSnapshot()
        {
            if (_stateTracker == null)
                return CreateEmptySnapshot();

            return new InputStateSnapshot(
                _stateTracker.GetVector2(InputActionId.Move), _stateTracker.GetVector2(InputActionId.Look), ActiveDevice,
                ActiveControlScheme, ActiveGamepadBrand, _stateTracker.IsPressed(InputActionId.Attack),
                _stateTracker.WasPressedThisFrame(InputActionId.Attack), _stateTracker.WasReleasedThisFrame(InputActionId.Attack));
        }

        private static InputStateSnapshot CreateEmptySnapshot()
        {
            return new InputStateSnapshot(Vector2.zero, Vector2.zero, InputDeviceType.Unknown, ControlSchemeId.KeyboardMouse,
                GamepadBrand.Unknown, false, false, false);
        }

        private void RecordInputBuffer()
        {
            if (_inputBuffer == null || _stateTracker == null || _registry == null)
                return;

            IReadOnlyList<InputActionId> actionIds = _registry.EnabledActionIds;
            for (int i = 0; i < actionIds.Count; i++)
            {
                InputActionId actionId = actionIds[i];
                if (!_stateTracker.WasPressedThisFrame(actionId))
                    continue;

                _inputBuffer.Record(actionId, InputPhase.Started, Time.frameCount);
            }
        }

        private void ApplyControlSchemeIfNeeded()
        {
            if (_deviceDetector == null || !_deviceDetector.IsAutoSchemeEnabled || _registry == null || _registry.Asset == null)
                return;

            _deviceDetector.TryApplyScheme(_registry.Asset, _deviceDetector.ActiveScheme);
        }

        private void BroadcastDeviceChangedIfNeeded()
        {
            if (_deviceDetector == null)
                return;

            if (_previousDevice == _deviceDetector.ActiveDevice
                && _previousScheme == _deviceDetector.ActiveScheme
                && _previousGamepadBrand == _deviceDetector.ActiveGamepadBrand)
            {
                return;
            }

            InputDeviceChangedEvent eventData = new InputDeviceChangedEvent(
                _previousDevice, _deviceDetector.ActiveDevice, _deviceDetector.ActiveScheme, _deviceDetector.ActiveGamepadBrand);

            _previousDevice = _deviceDetector.ActiveDevice;
            _previousScheme = _deviceDetector.ActiveScheme;
            _previousGamepadBrand = _deviceDetector.ActiveGamepadBrand;

            if (EventManager.TryGetInstance(out EventManager eventManager))
                eventManager.BroadcastEvent(eventData);
        }

        private void BroadcastContextChanged(InputContextId previous, InputContextId current)
        {
            _stateTracker?.ResetAll();

            if (!EventManager.TryGetInstance(out EventManager eventManager))
                return;

            eventManager.BroadcastEvent(new InputContextChangedEvent(previous, current));
        }

        private void UpdateTextInputBlocker()
        {
            if (_blockerRegistry == null)
                return;

            bool isTextInputFocused = InputTextFocusDetector.IsTextInputFocused();
            if (isTextInputFocused && _textInputBlockerId == 0)
            {
                _textInputBlockerId = _blockerRegistry.Push(this, InputBlockMask.Gameplay, InputBindingNames.TextInputFocusBlockReason);
                return;
            }

            if (!isTextInputFocused && _textInputBlockerId != 0)
            {
                _blockerRegistry.Pop(_textInputBlockerId);
                _textInputBlockerId = 0;
            }
        }

        private void UpdateMobileControlVisibility()
        {
            if (_mobileHud == null || !IsMobilePlatform() || !IsGamepadConnected)
                return;

            _mobileHud.SetVisible(false);
        }

        private bool CanQueryAction(InputActionId actionId)
        {
            if (_stateTracker == null)
                return false;

            if (!_isGlobalInputEnabled && !IsCutsceneAction(actionId))
                return false;

            return !IsActionBlocked(actionId);
        }

        private bool TryGetContextStack(out InputContextStack contextStack, string operationName)
        {
            contextStack = _contextStack;
            if (contextStack != null)
                return true;

            GameLogger.LogError($"InputManager.{operationName} failed, manager is not initialized.");
            return false;
        }

        private bool HasCutsceneSkipEnabled()
        {
            return _registry != null && _registry.IsMapEnabled(InputContextId.Cutscene);
        }

        private static bool IsCutsceneAction(InputActionId actionId)
        {
            return actionId == InputActionId.CutsceneSkip;
        }

        private static bool IsMobilePlatform()
        {
            return Application.platform == RuntimePlatform.Android
                || Application.platform == RuntimePlatform.IPhonePlayer;
        }
    }
}
