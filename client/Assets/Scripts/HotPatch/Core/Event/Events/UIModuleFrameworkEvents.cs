namespace Game.Core
{
    /// <summary>Prefab 加载完成并完成 BaseGUI 绑定（UI 框架事件均经 <see cref="EventManager"/> 收发）。</summary>
    public readonly struct UIGuiLoadedEvent
    {
        public string ModuleKey { get; }

        public UIGuiLoadedEvent(string moduleKey)
        {
            ModuleKey = moduleKey;
        }
    }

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

    /// <summary>根节点已 SetActive(false)（退场动画结束后）。</summary>
    public readonly struct UIModuleDeactiveEvent
    {
        public string ModuleKey { get; }

        public UIModuleDeactiveEvent(string moduleKey)
        {
            ModuleKey = moduleKey;
        }
    }

    /// <summary>
    /// 模块 <see cref="Game.Core.UI.Module.IUIModule.Hide"/> 流程结束时的关闭信号；
    /// 栈回退 / 场景与 Free 进池等框架逻辑监听。管理器主动 Close/CloseAll 时会抑制回调。
    /// </summary>
    public readonly struct UIModuleHideEvent
    {
        public string ModuleKey { get; }

        public UIModuleHideEvent(string moduleKey)
        {
            ModuleKey = moduleKey;
        }
    }

    /// <summary>模块销毁（如对象池超时），由 UIModuleManager 路由处理。</summary>
    public readonly struct UIModuleDestroyEvent
    {
        public string ModuleKey { get; }

        public UIModuleDestroyEvent(string moduleKey)
        {
            ModuleKey = moduleKey;
        }
    }

    /// <summary>预留：全屏栈变化（当前未接入）。</summary>
    public readonly struct UIFullScreenStackChangedEvent
    {
        public bool HasFullScreen { get; }
        public bool RequestsTodHidden { get; }

        public UIFullScreenStackChangedEvent(bool hasFullScreen, bool requestsTodHidden)
        {
            HasFullScreen = hasFullScreen;
            RequestsTodHidden = requestsTodHidden;
        }
    }

    /// <summary>预留：全屏 UI 导致的 TOD/环境遮罩变化。</summary>
    public readonly struct UITodOverlayChangedEvent
    {
        public bool IsHidden { get; }
        public string SourceModuleKey { get; }

        public UITodOverlayChangedEvent(bool isHidden, string sourceModuleKey)
        {
            IsHidden = isHidden;
            SourceModuleKey = sourceModuleKey;
        }
    }
}
