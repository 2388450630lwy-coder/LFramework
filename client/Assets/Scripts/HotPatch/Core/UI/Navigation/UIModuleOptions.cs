namespace Game.Core
{
    public enum UIInstanceMode
    {
        /// <summary>
        /// 同名界面只保留一个实例。已打开时回到该实例。
        /// </summary>
        Singleton,

        /// <summary>
        /// 每次打开都创建新实例。
        /// </summary>
        Multiple,
    }

    public enum UINavigationMode
    {
        /// <summary>
        /// 压入导航栈。单例已在栈中时回到该界面。
        /// </summary>
        Push,

        /// <summary>
        /// 替换栈顶。单例已在栈中时回到该界面。
        /// </summary>
        Replace,

        /// <summary>
        /// 关闭栈顶并回到上一层。
        /// </summary>
        Pop,

        /// <summary>
        /// 退回到栈中指定的界面。传入 returnEntryId 时退回到该入栈记录。
        /// </summary>
        PopTo,

        /// <summary>
        /// 清空导航栈。目标不是 Base 时保留最近的 Base。
        /// </summary>
        Reset,

        /// <summary>
        /// 切换 Middle 层界面，清空栈并保留最近的 Base。
        /// </summary>
        Switch,

        /// <summary>
        /// 在导航栈外打开，不参与返回。
        /// </summary>
        Free,
    }

    public enum UICoverMode
    {
        /// <summary>
        /// 不做任何操作。
        /// </summary>
        None,

        /// <summary>
        /// 隐藏下层界面。
        /// </summary>
        HidePrevious,
    }
}
