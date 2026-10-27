namespace Game.Core
{
    /// <summary>
    /// 当前活跃输入设备类型，由 InputDeviceDetector 根据 Input System 设备类型解析。
    /// </summary>
    public enum InputDeviceType
    {
        /// <summary>无法映射的 Input System 设备。</summary>
        Unknown = 0,

        /// <summary>键盘、鼠标、触控笔等键鼠类设备。</summary>
        KeyboardMouse = 1,

        /// <summary>手柄（Xbox / PlayStation / Switch 等）。</summary>
        Gamepad = 2,

        /// <summary>触摸屏；移动端无手柄时默认使用。</summary>
        Touch = 3,
    }
}
