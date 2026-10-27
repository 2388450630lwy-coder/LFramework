namespace Game.Core
{
    /// <summary>
    /// 控制方案 ID，与 <c>GameInputActions.inputactions</c> 中的 Control Scheme 一一对应。
    /// </summary>
    public enum ControlSchemeId
    {
        /// <summary>KeyboardMouse 方案：WASD、鼠标、键盘快捷键。</summary>
        KeyboardMouse = 0,

        /// <summary>Gamepad 方案：摇杆、肩键、Face 按钮。</summary>
        Gamepad = 1,

        /// <summary>Touch 方案：触屏虚拟控件（待 Mobile HUD 接入）。</summary>
        Touch = 2,
    }
}
