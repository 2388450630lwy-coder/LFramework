namespace Game.Core
{
    /// <summary>界面导航或浮层提交显示后触发（含刷新）。</summary>
    public readonly struct UIModuleShownEvent
    {
        public string GUIName { get; }

        public UIModuleShownEvent(string guiName)
        {
            GUIName = guiName;
        }
    }

    /// <summary>界面导航或浮层提交隐藏后触发。</summary>
    public readonly struct UIModuleHiddenEvent
    {
        public string GUIName { get; }

        public UIModuleHiddenEvent(string guiName)
        {
            GUIName = guiName;
        }
    }
}
