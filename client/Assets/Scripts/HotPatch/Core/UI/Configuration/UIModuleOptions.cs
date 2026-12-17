namespace Game.Core
{
    public enum UIInstanceMode
    {
        Singleton,

        Multiple,
    }

    public enum UINavigationMode
    {
        /// <summary>入栈，已有单例则返回该页。</summary>
        Push,

        /// <summary>替换栈顶，已有单例则返回该页。</summary>
        Replace,

        /// <summary>关闭栈顶并回到上一层。</summary>
        Pop,
        
        /// <summary> 退回到栈中指定的界面。传入 returnEntryId 时退回到该入栈记录。默认返回栈顶。</summary>
        PopTo,

        /// <summary>重置栈，目标非 Base 时保留最近的 Base。</summary>
        Reset,

        /// <summary>仅切换 Middle 层，保留最近的 Base。</summary>
        Switch,

        /// <summary>独立于导航栈，阻挡输入时也拦截返回。</summary>
        Free,
    }

    public enum UICoverMode
    {
        None,

        /// <summary>挂起下层页面并保留栈记录。</summary>
        HidePrevious,
    }
}
