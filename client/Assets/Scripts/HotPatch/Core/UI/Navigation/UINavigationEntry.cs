using System;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    /// <summary>
    /// 页面在导航系统中的一条运行时记录，关联注册信息、模块实例和返回目标。
    /// 页面挂起时，记录和实例一起保留在栈中，返回时恢复原实例。Free 页面沿用此结构，单独管理。
    /// </summary>
    internal class UINavigationEntry
    {
        // 同名多实例共享注册信息，按记录 ID 可以精确返回其中一个。
        public long Id { get; }

        public UIModuleRegistration Registration { get; }

        // 返回时优先跳到指定记录。未指定或目标已出栈时，退回上一层。
        public long? ReturnEntryId { get; set; }

        // 先创建候选记录，导航方案确定需要新页面后才分配实例。
        public IUIModule Module { get; set; }

        // 将打开参数传给模块的回调。栈内页面保留上次生效的回调，刷新失败时用它恢复参数。
        public Action<IUIModule> ApplyArgs { get; set; }

        public UINavigationEntry(long id, UIModuleRegistration registration, long? returnEntryId = null,
            Action<IUIModule> applyArgs = null)
        {
            Id = id;
            Registration = registration;
            ReturnEntryId = returnEntryId;
            ApplyArgs = applyArgs;
        }
    }
}
