namespace Game.Core
{
    /// <summary>界面 GUI 已显示（含 ReShow）。</summary>
    public readonly struct UIModuleShownEvent
    {
        public string ModuleKey { get; }

        public UIModuleShownEvent(string moduleKey)
        {
            ModuleKey = moduleKey;
        }
    }

    /// <summary>界面 GUI 已隐藏（Deactivate 前/动画路径中触发）。</summary>
    public readonly struct UIModuleHiddenEvent
    {
        public string ModuleKey { get; }

        public UIModuleHiddenEvent(string moduleKey)
        {
            ModuleKey = moduleKey;
        }
    }
}
