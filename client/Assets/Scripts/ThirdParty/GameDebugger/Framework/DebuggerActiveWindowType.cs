namespace Debugger
{
    public enum DebuggerActiveWindowType
    {
        //总是打开
        AlwaysOpen,
        //仅在开发模式打开
        OnlyOpenWhenDevelopment,
        //仅在编辑器打开
        OnlyOpenInEditor,
        //总是关闭
        AlwaysClose,
    }
}

