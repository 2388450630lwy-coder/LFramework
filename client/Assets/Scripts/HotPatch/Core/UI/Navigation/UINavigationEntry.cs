using System;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    internal sealed class UINavigationEntry
    {
        public long Id { get; }
        public UIRoute Route { get; }
        public long? ReturnEntryId { get; set; }
        public IUIModule Module { get; set; }
        public Action<IUIModule> ApplyArgs { get; set; }
        public object SavedState { get; set; }

        public UINavigationEntry(long id, UIRoute route, long? returnEntryId = null, Action<IUIModule> applyArgs = null)
        {
            Id = id;
            Route = route;
            ReturnEntryId = returnEntryId;
            ApplyArgs = applyArgs;
        }
    }
}
