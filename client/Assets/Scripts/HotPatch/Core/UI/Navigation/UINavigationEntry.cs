using System;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UINavigationEntry
    {
        public long Id { get; }
        public UIModuleRegistration Registration { get; }
        public long? ReturnEntryId { get; set; }
        public IUIModule Module { get; set; }
        public Action<IUIModule> ApplyArgs { get; set; }
        public object SavedState { get; set; }

        public UINavigationEntry(long id, UIModuleRegistration registration, long? returnEntryId = null, Action<IUIModule> applyArgs = null)
        {
            Id = id;
            Registration = registration;
            ReturnEntryId = returnEntryId;
            ApplyArgs = applyArgs;
        }
    }
}
