using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;

namespace Game.Core.Internal
{
    internal sealed class InputDeviceDetector
    {
        private const float DeviceSwitchTimeoutSeconds = 3f;

        private bool _isAutoSchemeEnabled = true;
        private double _lastInputTime;

        public InputDeviceType ActiveDevice { get; private set; } = InputDeviceType.KeyboardMouse;
        public GamepadBrand ActiveGamepadBrand { get; private set; } = GamepadBrand.Unknown;
        public ControlSchemeId ActiveScheme { get; private set; } = ControlSchemeId.KeyboardMouse;

        public bool IsAutoSchemeEnabled
        {
            get { return _isAutoSchemeEnabled; }
            set { _isAutoSchemeEnabled = value; }
        }

        public bool IsGamepadConnected
        {
            get { return Gamepad.current != null; }
        }

        public void Initialize()
        {
            InputSystem.onEvent += OnInputEvent;
        }

        public void Release()
        {
            InputSystem.onEvent -= OnInputEvent;
        }

        public void Update()
        {
            if (IsMobilePlatform() && !IsGamepadConnected)
            {
                SetActiveDevice(InputDeviceType.Touch, GamepadBrand.Unknown, ControlSchemeId.Touch);
                return;
            }

            if (Time.timeAsDouble - _lastInputTime <= DeviceSwitchTimeoutSeconds || IsMobilePlatform())
                return;

            if (IsGamepadConnected && ActiveDevice == InputDeviceType.Gamepad)
                return;

            if (Keyboard.current != null || Mouse.current != null)
                SetActiveDevice(InputDeviceType.KeyboardMouse, GamepadBrand.Unknown, ControlSchemeId.KeyboardMouse);
        }

        public bool TryApplyScheme(InputActionAsset asset, ControlSchemeId schemeId)
        {
            if (asset == null)
                return false;

            string schemeName = ResolveSchemeName(schemeId);
            InputControlScheme? scheme = asset.FindControlScheme(schemeName);
            if (scheme == null)
                return false;

            asset.bindingMask = new InputBinding { groups = schemeName };
            ActiveScheme = schemeId;
            return true;
        }

        private void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (device == null)
                return;

            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>())
                return;

            _lastInputTime = Time.timeAsDouble;

            InputDeviceType deviceType = ResolveDeviceType(device);
            GamepadBrand gamepadBrand = ResolveGamepadBrand(device);
            ControlSchemeId scheme = ResolveControlScheme(deviceType);
            SetActiveDevice(deviceType, gamepadBrand, scheme);
        }

        private void SetActiveDevice(InputDeviceType deviceType, GamepadBrand gamepadBrand, ControlSchemeId scheme)
        {
            ActiveDevice = deviceType;
            ActiveGamepadBrand = gamepadBrand;

            if (!_isAutoSchemeEnabled)
                return;

            ActiveScheme = scheme;
        }

        private static string ResolveSchemeName(ControlSchemeId schemeId)
        {
            switch (schemeId)
            {
                case ControlSchemeId.Gamepad:
                    return InputBindingNames.SchemeGamepad;
                case ControlSchemeId.Touch:
                    return InputBindingNames.SchemeTouch;
                default:
                    return InputBindingNames.SchemeKeyboardMouse;
            }
        }

        private static ControlSchemeId ResolveControlScheme(InputDeviceType deviceType)
        {
            switch (deviceType)
            {
                case InputDeviceType.Gamepad: // → GameInputActions / Gamepad
                    return ControlSchemeId.Gamepad;
                case InputDeviceType.Touch: // → GameInputActions / Touch
                    return ControlSchemeId.Touch;
                default: // KeyboardMouse、Unknown 等均回落到键鼠方案
                    return ControlSchemeId.KeyboardMouse;
            }
        }

        private static InputDeviceType ResolveDeviceType(InputDevice device)
        {
            if (device is Gamepad)
                return InputDeviceType.Gamepad;

            if (device is Touchscreen)
                return InputDeviceType.Touch;

            // Pen 归入键鼠类，与 PC 触控笔场景一致
            if (device is Keyboard || device is Mouse || device is Pen)
                return InputDeviceType.KeyboardMouse;

            return InputDeviceType.Unknown;
        }

        private static GamepadBrand ResolveGamepadBrand(InputDevice device)
        {
            // 检测顺序：先匹配具体品牌，再回落到通用 Gamepad
            if (device is DualShockGamepad)
                return GamepadBrand.PlayStation;

            if (device is XInputController)
                return GamepadBrand.Xbox;

            if (device is SwitchProControllerHID)
                return GamepadBrand.Switch;

            if (device is Gamepad)
                return GamepadBrand.Unknown;

            return GamepadBrand.Unknown;
        }

        private static bool IsMobilePlatform()
        {
            return Application.platform == RuntimePlatform.Android
                || Application.platform == RuntimePlatform.IPhonePlayer;
        }
    }
}
