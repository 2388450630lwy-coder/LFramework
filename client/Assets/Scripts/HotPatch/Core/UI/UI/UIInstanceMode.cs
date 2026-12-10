namespace Game.Core
{
    public enum UIInstanceMode
    {
        /// <summary>
        /// 同一路由只保留一个实例。已打开时回到该实例。
        /// </summary>
        Singleton,

        /// <summary>
        /// 每次打开都创建新实例。
        /// </summary>
        Multiple,
    }
}
