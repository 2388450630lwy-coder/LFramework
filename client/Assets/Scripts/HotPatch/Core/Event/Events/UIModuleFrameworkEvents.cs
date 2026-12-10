namespace Game.Core
{
    /// <summary>界面导航或浮层提交显示后触发（含刷新）。</summary>
    public readonly struct UIModuleShownEvent
    {
        public string RouteId { get; }

        public UIModuleShownEvent(string routeId)
        {
            RouteId = routeId;
        }
    }

    /// <summary>界面导航或浮层提交隐藏后触发。</summary>
    public readonly struct UIModuleHiddenEvent
    {
        public string RouteId { get; }

        public UIModuleHiddenEvent(string routeId)
        {
            RouteId = routeId;
        }
    }
}
