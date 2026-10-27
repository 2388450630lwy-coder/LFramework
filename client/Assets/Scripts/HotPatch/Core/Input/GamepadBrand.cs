namespace Game.Core
{
    /// <summary>
    /// 手柄品牌，用于键位提示图标区分；非手柄设备或未识别型号时为 <see cref="Unknown"/>。
    /// </summary>
    public enum GamepadBrand
    {
        Unknown = 0,
        Xbox = 1,
        PlayStation = 2,
        Switch = 3,
    }
}
