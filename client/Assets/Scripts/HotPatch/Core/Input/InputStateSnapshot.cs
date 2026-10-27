using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 单帧输入状态快照，供 ControllerManager 等模块轮询，避免直接依赖 Input System。
    /// </summary>
    public readonly struct InputStateSnapshot
    {
        public Vector2 Move { get; }
        public Vector2 Look { get; }
        public InputDeviceType ActiveDevice { get; }
        public ControlSchemeId ActiveScheme { get; }
        public GamepadBrand ActiveGamepadBrand { get; }

        public bool IsAttackPressed { get; }
        public bool WasAttackPressedThisFrame { get; }
        public bool WasAttackReleasedThisFrame { get; }

        internal InputStateSnapshot(Vector2 move, Vector2 look, InputDeviceType activeDevice, ControlSchemeId activeScheme,
            GamepadBrand activeGamepadBrand, bool isAttackPressed, bool wasAttackPressedThisFrame, bool wasAttackReleasedThisFrame)
        {
            Move = move;
            Look = look;
            ActiveDevice = activeDevice;
            ActiveScheme = activeScheme;
            ActiveGamepadBrand = activeGamepadBrand;
            IsAttackPressed = isAttackPressed;
            WasAttackPressedThisFrame = wasAttackPressedThisFrame;
            WasAttackReleasedThisFrame = wasAttackReleasedThisFrame;
        }
    }
}
