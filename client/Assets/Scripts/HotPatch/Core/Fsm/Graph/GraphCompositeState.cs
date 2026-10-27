namespace Game.Core
{
    /// <summary>
    /// 图驱动的通用组合状态容器（无自定义逻辑时使用）。
    /// </summary>
    public sealed class GraphCompositeState<TOwner> : CompositeFsmState<TOwner> where TOwner : class
    {
        public GraphCompositeState()
        {
        }
    }
}
