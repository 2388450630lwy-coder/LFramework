using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIEntry
    {
        public long Id { get; }

        public UIModuleRegistration Registration { get; }

        // 返回时优先跳到指定记录。未指定或目标已出栈时，退回上一层。
        public long? ReturnEntryId { get; set; }

        // 先创建候选记录，导航方案确定需要新页面后才分配实例。
        public IUIModule Module { get; set; }

        public UIEntry(long id, UIModuleRegistration registration, long? returnEntryId = null)
        {
            Id = id;
            Registration = registration;
            ReturnEntryId = returnEntryId;
        }
    }
}
